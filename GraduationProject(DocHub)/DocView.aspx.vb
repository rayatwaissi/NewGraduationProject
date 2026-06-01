Imports System.Data.SqlClient
Imports System.Configuration
Imports System.IO

Public Class DocView
    Inherits System.Web.UI.Page

    Private Function GetConnection() As SqlConnection
        Return New SqlConnection(ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString)
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If

        If Not IsPostBack Then
            Dim docID As Integer = 0
            If Not Integer.TryParse(Request.QueryString("id"), docID) OrElse docID = 0 Then
                Response.Redirect("DocLibrary.aspx")
            End If

            LoadDocument(docID)
            LoadVersions(docID)
            SetButtonVisibility(docID)
        End If
    End Sub

    Private Sub LoadDocument(docID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()
            Dim cmd As New SqlCommand("
                SELECT
                    d.DocumentID,
                    d.DocumentName,
                    d.FileType,
                    d.FilePath,
                    d.AcademicYear,
                    d.IsPublic,
                    d.CurrentVersion,
                    d.UploadDate,
                    d.UploadedBy,
                    c.CategoryName,
                    u.FullName AS UploaderName,
                    (
                        SELECT TOP 1 dv.CreatedAt
                        FROM Document_Versions dv
                        WHERE dv.DocumentID = d.DocumentID
                        ORDER BY dv.VersionNumber DESC
                    ) AS LastEdit,
                    (
                        SELECT STRING_AGG(DeptName, ', ')
                        FROM (
                            SELECT DISTINCT dept2.DeptName
                            FROM Document_Programs dp2
                            INNER JOIN Programs p2 ON dp2.ProgramID = p2.ProgramID
                            INNER JOIN Departments dept2 ON p2.DeptID = dept2.DeptID
                            WHERE dp2.DocumentID = d.DocumentID
                        ) AS UniqueDepts
                    ) AS DeptName,
                    (
                        SELECT STRING_AGG(p3.ProgramName, ', ')
                        FROM Document_Programs dp3
                        INNER JOIN Programs p3 ON dp3.ProgramID = p3.ProgramID
                        WHERE dp3.DocumentID = d.DocumentID
                    ) AS ProgramName
                FROM Documents d
                LEFT JOIN Categories c ON d.CategoryID = c.CategoryID
                LEFT JOIN Users u ON d.UploadedBy = u.UserID
                WHERE d.DocumentID = @DocID AND d.IsDeleted = 0
            ", con)
            cmd.Parameters.AddWithValue("@DocID", docID)

            Dim dr As SqlDataReader = cmd.ExecuteReader()
            If dr.Read() Then
                ' Basic info
                lblDocName.Text = dr("DocumentName").ToString()
                lblFileName.Text = dr("DocumentName").ToString()
                lblFileType.Text = dr("FileType").ToString().ToUpper()
                lblDept.Text = If(IsDBNull(dr("DeptName")), "—", dr("DeptName").ToString())
                lblProgram.Text = If(IsDBNull(dr("ProgramName")), "—", dr("ProgramName").ToString().Replace(", ", "<br/>"))
                lblCategory.Text = If(IsDBNull(dr("CategoryName")), "—", dr("CategoryName").ToString())
                lblYear.Text = If(IsDBNull(dr("AcademicYear")), "—", dr("AcademicYear").ToString())
                lblUploadedBy.Text = "Dr. " & dr("UploaderName").ToString()
                lblUploadDate.Text = CDate(dr("UploadDate")).ToString("MMM dd, yyyy")
                lblAccess.Text = If(dr("IsPublic") = True, "Public", "Restricted")

                ' Last edit
                If Not IsDBNull(dr("LastEdit")) Then
                    lblLastEdit.Text = CDate(dr("LastEdit")).ToString("MMM dd, yyyy")
                Else
                    lblLastEdit.Text = "—"
                End If

                ' Breadcrumb
                lblBreadDept.Text = If(IsDBNull(dr("DeptName")), "—", dr("DeptName").ToString())
                lblBreadName.Text = dr("DocumentName").ToString()

                ' File type
                Dim fileType As String = dr("FileType").ToString().ToLower()

                Dim previewable As Boolean = (fileType = "pdf" OrElse
                                              fileType = "jpg" OrElse
                                              fileType = "jpeg" OrElse
                                              fileType = "png" OrElse
                                              fileType = "gif" OrElse
                                              fileType = "txt")


                Dim filePath As String = ""
                If Not IsDBNull(dr("FilePath")) Then
                    filePath = dr("FilePath").ToString().Trim()
                End If

                ' Store in ViewState BEFORE closing reader
                ViewState("UploaderID") = dr("UploadedBy")
                ViewState("DocID") = docID
                ViewState("FileType") = fileType
                ViewState("FilePath") = filePath

                dr.Close()

                ' Check if a specific version was requested
                Dim versionID As Integer = 0
                If Integer.TryParse(Request.QueryString("versionID"), versionID) AndAlso versionID > 0 Then
                    Dim con2 As SqlConnection = GetConnection()
                    Try
                        con2.Open()
                        Dim cmdV As New SqlCommand("SELECT FilePath FROM Document_Versions WHERE VersionID = @VID", con2)
                        cmdV.Parameters.AddWithValue("@VID", versionID)
                        Dim result As Object = cmdV.ExecuteScalar()
                        If result IsNot Nothing Then
                            filePath = result.ToString().Trim()
                            ViewState("FilePath") = filePath
                        End If
                    Finally
                        con2.Close()
                    End Try
                End If

                ' ── Preview logic ──
                If previewable AndAlso Not String.IsNullOrEmpty(filePath) Then
                    ' Physical previewable file
                    docFrame.Visible = True
                    pnlNoPreview.Visible = False
                    pnlPrint.Visible = (fileType = "pdf" OrElse
                    fileType = "jpg" OrElse
                    fileType = "jpeg" OrElse
                    fileType = "png" OrElse
                    fileType = "gif" OrElse
                    fileType = "txt")
                    docFrame.Attributes("src") = ResolveUrl(filePath)

                Else
                    ' Word / Excel / other — no preview
                    docFrame.Visible = False
                    pnlNoPreview.Visible = True
                    pnlPrint.Visible = False
                End If

            Else
                dr.Close()
                Response.Redirect("DocLibrary.aspx")
            End If

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub LoadVersions(docID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()
            Dim roleID As Integer = Session("RoleID")
            Dim userID As Integer = Session("UserID")

            ' Staff (role 7) — check Document_Access for download permission
            Dim canDownload As Boolean = True
            If roleID = 7 Then
                Dim cmdAccess As New SqlCommand("
                    SELECT COUNT(*) FROM Document_Access
                    WHERE DocumentID = @DocID AND UserID = @UserID
                    AND AccessLevel IN ('View + Download', 'Edit', 'Full Access')
                ", con)
                cmdAccess.Parameters.AddWithValue("@DocID", docID)
                cmdAccess.Parameters.AddWithValue("@UserID", userID)
                canDownload = CInt(cmdAccess.ExecuteScalar()) > 0
            End If

            Dim maxVersion As Integer = 0
            Dim cmdMax As New SqlCommand("
                SELECT ISNULL(MAX(VersionNumber), 0) FROM Document_Versions WHERE DocumentID = @DocID
            ", con)
            cmdMax.Parameters.AddWithValue("@DocID", docID)
            maxVersion = CInt(cmdMax.ExecuteScalar())

            Dim cmd As New SqlCommand("
                SELECT
                    MAX(dv.VersionID) AS VersionID,
                    dv.VersionNumber,
                    MAX(dv.FilePath) AS FilePath,
                    (SELECT TOP 1 dv3.EditComment FROM Document_Versions dv3
                             WHERE dv3.DocumentID = @DocID AND dv3.VersionNumber = dv.VersionNumber
                             AND dv3.IsDeleted = 0
                             ORDER BY dv3.CreatedAt DESC) AS Notes,
                    MAX(dv.CreatedAt) AS UploadDate,
                (SELECT TOP 1 u2.FullName FROM Document_Versions dv2
                         LEFT JOIN Users u2 ON dv2.EditedBy = u2.UserID
                         WHERE dv2.DocumentID = @DocID AND dv2.VersionNumber = dv.VersionNumber
                         ORDER BY dv2.CreatedAt DESC) AS UploadedBy,
                    CASE WHEN dv.VersionNumber = @MaxVersion THEN 1 ELSE 0 END AS IsLatest
                FROM Document_Versions dv
                WHERE dv.DocumentID = @DocID
                AND dv.IsFileVersion = 1
                AND dv.IsDeleted = 0
                GROUP BY dv.VersionNumber
                ORDER BY dv.VersionNumber DESC
            ", con)
            cmd.Parameters.AddWithValue("@DocID", docID)
            cmd.Parameters.AddWithValue("@MaxVersion", maxVersion)

            Dim da As New SqlDataAdapter(cmd)
            Dim dt As New DataTable()
            da.Fill(dt)

            dt.Columns.Add("CanDownload", GetType(Boolean))
            For Each row As DataRow In dt.Rows
                row("CanDownload") = canDownload
            Next

            repVersions.DataSource = dt
            repVersions.DataBind()

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub SetButtonVisibility(docID As Integer)
        Dim roleID As Integer = Session("RoleID")
        Dim userID As Integer = Session("UserID")

        Dim fileType As String = ""
        If ViewState("FileType") IsNot Nothing Then
            fileType = ViewState("FileType").ToString()
        End If

        ' Check Document_Access for this user
        Dim accessLevel As String = ""
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()
            Dim cmdAccess As New SqlCommand("
                SELECT AccessLevel FROM Document_Access
                WHERE DocumentID = @DocID AND UserID = @UserID
            ", con)
            cmdAccess.Parameters.AddWithValue("@DocID", docID)
            cmdAccess.Parameters.AddWithValue("@UserID", userID)
            Dim result As Object = cmdAccess.ExecuteScalar()
            If result IsNot Nothing Then accessLevel = result.ToString()
        Finally
            con.Close()
        End Try

        ' ── Roles 1-4: Dean, Vice Dean, VP Quality, Quality Office ──
        If roleID >= 1 AndAlso roleID <= 4 Then
            btnDownload.Visible = True
            btnEdit.Visible = True
            btnDelete.Visible = True
            pnlPrint.Visible = True
            pnlShare.Visible = True
            lblAccess.Text = "Public"
            Return
        End If

        Dim isWordOrExcel As Boolean = (fileType = "doc" OrElse fileType = "docx" OrElse
                                fileType = "xls" OrElse fileType = "xlsx")

        ' Hide all buttons by default
        btnDownload.Visible = False
        btnEdit.Visible = False
        btnDelete.Visible = False
        pnlPrint.Visible = False
        pnlShare.Visible = False

        ' ── Role 5: Department Head ──
        If roleID = 5 AndAlso accessLevel = "" Then
            Dim deptID As Integer = 0
            If Session("DeptID") IsNot Nothing Then deptID = CInt(Session("DeptID"))
            If deptID > 0 Then
                Dim con2 As SqlConnection = GetConnection()
                Try
                    con2.Open()
                    Dim cmdDept As New SqlCommand("
                SELECT COUNT(*) FROM Document_Programs dp
                INNER JOIN Programs p ON dp.ProgramID = p.ProgramID
                WHERE dp.DocumentID = @DocID AND p.DeptID = @DeptID
            ", con2)
                    cmdDept.Parameters.AddWithValue("@DocID", docID)
                    cmdDept.Parameters.AddWithValue("@DeptID", deptID)
                    If CInt(cmdDept.ExecuteScalar()) > 0 Then
                        accessLevel = "View Only" ' minimum for their dept
                    End If
                Finally
                    con2.Close()
                End Try
            End If
        End If

        ' ── Role 6: Quality Liaison ──
        If roleID = 6 AndAlso accessLevel = "" Then
            Dim deptID As Integer = 0
            If Session("DeptID") IsNot Nothing Then deptID = CInt(Session("DeptID"))
            If deptID > 0 Then
                Dim con3 As SqlConnection = GetConnection()
                Try
                    con3.Open()
                    Dim cmdDept As New SqlCommand("
                SELECT COUNT(*) FROM Document_Programs dp
                INNER JOIN Programs p ON dp.ProgramID = p.ProgramID
                WHERE dp.DocumentID = @DocID AND p.DeptID = @DeptID
            ", con3)
                    cmdDept.Parameters.AddWithValue("@DocID", docID)
                    cmdDept.Parameters.AddWithValue("@DeptID", deptID)
                    If CInt(cmdDept.ExecuteScalar()) > 0 Then
                        accessLevel = "View Only" ' minimum for their dept
                    End If
                Finally
                    con3.Close()
                End Try
            End If
        End If

        Select Case accessLevel
            Case "View Only"
                btnDownload.Visible = isWordOrExcel
                pnlShare.Visible = False

            Case "View + Download"
                btnDownload.Visible = True
                pnlShare.Visible = False

            Case "Edit"
                btnDownload.Visible = True
                btnEdit.Visible = True
                pnlShare.Visible = False

            Case "Full Access"
                btnDownload.Visible = True
                btnEdit.Visible = True
                btnDelete.Visible = True
                pnlPrint.Visible = True
                pnlShare.Visible = True
                lblAccess.Text = "Public"

            Case Else
                ' No access at all — Role 7 with no Document_Access record
                btnDownload.Visible = False
                pnlShare.Visible = False
        End Select

    End Sub

    Protected Sub btnDownload_Click(sender As Object, e As EventArgs)
        Dim filePath As String = hfCurrentFilePath.Value

        ' Fall back to latest version if no version selected
        If String.IsNullOrEmpty(filePath) Then
            filePath = ViewState("FilePath").ToString()
        End If

        Dim mappedPath As String = Server.MapPath(filePath)
        Dim fileName As String = Path.GetFileName(mappedPath)

        If File.Exists(mappedPath) Then
            Response.ContentType = "application/octet-stream"
            Response.AppendHeader("Content-Disposition", "attachment; filename=""" & fileName & """")
            Response.TransmitFile(mappedPath)
            Response.End()
        Else
            Response.Write("File not found on server.")
        End If
    End Sub

    Protected Sub btnEdit_Click(sender As Object, e As EventArgs)
        Response.Redirect("EditPage.aspx?DocID=" & ViewState("DocID"))
    End Sub

    Protected Sub btnDelete_Click(sender As Object, e As EventArgs)
        Dim docID As String = Request.QueryString("id")
        If String.IsNullOrEmpty(docID) Then docID = Request.QueryString("DocID")
        If String.IsNullOrEmpty(docID) Then Return

        Dim connStr As String = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString
        Dim userID As Integer = Convert.ToInt32(Session("UserID"))

        ' Use the currently previewed version, fall back to current version
        Dim versionID As Integer = 0
        If Not Integer.TryParse(hfCurrentVersionID.Value, versionID) OrElse versionID = 0 Then
            ' Fall back to current version
            Using conn2 As New SqlConnection(connStr)
                conn2.Open()
                Dim getVersionCmd As New SqlCommand("
                SELECT VersionID FROM Document_Versions 
                WHERE DocumentID = @DocID AND VersionNumber = (
                    SELECT CurrentVersion FROM Documents WHERE DocumentID = @DocID
                ) AND IsDeleted = 0
                ORDER BY CreatedAt DESC", conn2)
                getVersionCmd.Parameters.AddWithValue("@DocID", Convert.ToInt32(docID))
                Dim result As Object = getVersionCmd.ExecuteScalar()
                If result IsNot Nothing Then versionID = CInt(result)
            End Using
        End If

        If versionID = 0 Then
            Response.Redirect("DocLibrary.aspx")
            Return
        End If

        Using conn As New SqlConnection(connStr)
            conn.Open()

            ' Get VersionNumber from VersionID
            Dim getNumCmd As New SqlCommand("
                SELECT VersionNumber FROM Document_Versions 
                WHERE VersionID = @VID", conn)
            getNumCmd.Parameters.AddWithValue("@VID", versionID)
            Dim versionNumber As Integer = CInt(getNumCmd.ExecuteScalar())

            ' Soft delete ALL rows with this VersionNumber
            Dim delVersionCmd As New SqlCommand("
                UPDATE Document_Versions 
                SET IsDeleted = 1, DeletedAt = GETDATE(), DeletedBy = @UserID 
                WHERE DocumentID = @DocID AND VersionNumber = @VersionNumber", conn)
            delVersionCmd.Parameters.AddWithValue("@UserID", userID)
            delVersionCmd.Parameters.AddWithValue("@DocID", Convert.ToInt32(docID))
            delVersionCmd.Parameters.AddWithValue("@VersionNumber", versionNumber)
            delVersionCmd.ExecuteNonQuery()

            ' Check remaining file versions
            Dim getLatestCmd As New SqlCommand("
                SELECT MAX(VersionNumber) FROM Document_Versions 
                WHERE DocumentID = @DocID AND IsDeleted = 0
                AND IsFileVersion = 1", conn)
            getLatestCmd.Parameters.AddWithValue("@DocID", Convert.ToInt32(docID))
            Dim latestVersion As Object = getLatestCmd.ExecuteScalar()

            If latestVersion Is DBNull.Value OrElse latestVersion Is Nothing Then
                ' No versions left — soft delete the document
                Dim delDocCmd As New SqlCommand("
                    UPDATE Documents 
                    SET IsDeleted = 1, DeletedBy = @UserID, DeletedAt = GETDATE(), CurrentVersion = 0
                    WHERE DocumentID = @DocID", conn)
                delDocCmd.Parameters.AddWithValue("@UserID", userID)
                delDocCmd.Parameters.AddWithValue("@DocID", Convert.ToInt32(docID))
                delDocCmd.ExecuteNonQuery()
            Else
                ' Get the file path of the latest remaining version
                Dim getPathCmd As New SqlCommand("
                    SELECT TOP 1 FilePath FROM Document_Versions
                    WHERE DocumentID = @DocID AND VersionNumber = @Version
                    AND IsFileVersion = 1 AND IsDeleted = 0
                    ORDER BY CreatedAt DESC", conn)
                getPathCmd.Parameters.AddWithValue("@DocID", Convert.ToInt32(docID))
                getPathCmd.Parameters.AddWithValue("@Version", CInt(latestVersion))
                Dim newFilePath As Object = getPathCmd.ExecuteScalar()

                Dim updateCmd As New SqlCommand("
                    UPDATE Documents 
                    SET CurrentVersion = @Version,
                        FilePath = @FilePath
                    WHERE DocumentID = @DocID", conn)
                updateCmd.Parameters.AddWithValue("@Version", CInt(latestVersion))
                updateCmd.Parameters.AddWithValue("@FilePath", If(newFilePath IsNot Nothing, newFilePath.ToString(), ""))
                updateCmd.Parameters.AddWithValue("@DocID", Convert.ToInt32(docID))
                updateCmd.ExecuteNonQuery()
            End If
        End Using

        Response.Redirect("DocLibrary.aspx")
    End Sub

    Protected Sub btnShareEmail_Click(sender As Object, e As EventArgs)
        Dim docID As Integer = CInt(ViewState("DocID"))
        Dim docName As String = lblDocName.Text
        Dim pageUrl As String = Request.Url.Scheme & "://" & Request.Url.Host & ResolveUrl("~/DocView.aspx?id=" & docID)
        Response.Redirect("mailto:?subject=" & Server.UrlEncode("Document: " & docName) & "&body=" & Server.UrlEncode("Please find the document here: " & pageUrl))
    End Sub

    Protected Sub repVersions_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        If e.CommandName = "DownloadVersion" Then
            Dim versionID As Integer = CInt(e.CommandArgument)
            Dim con As SqlConnection = GetConnection()
            Try
                con.Open()
                Dim cmd As New SqlCommand("SELECT FilePath FROM Document_Versions WHERE VersionID = @VID", con)
                cmd.Parameters.AddWithValue("@VID", versionID)
                Dim result As Object = cmd.ExecuteScalar()
                If result IsNot Nothing Then
                    Dim filePath As String = Server.MapPath(result.ToString())
                    If File.Exists(filePath) Then
                        Response.ContentType = "application/octet-stream"
                        Response.AppendHeader("Content-Disposition", "attachment; filename=""" & Path.GetFileName(filePath) & """")
                        Response.TransmitFile(filePath)
                        Response.End()
                    End If
                End If
            Catch ex As Exception
                Response.Write(ex.Message)
            Finally
                If con.State = Data.ConnectionState.Open Then con.Close()
            End Try
        End If
    End Sub

End Class