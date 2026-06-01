Imports System.Data.SqlClient
Imports System.Configuration

Public Class DocLibrary
    Inherits System.Web.UI.Page

    Dim currentPage As Integer = 1
    Dim pageSize As Integer = 10

    Private Function GetConnection() As SqlConnection
        Return New SqlConnection(ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString)
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If

        If Not IsPostBack Then
            LoadFilters()
            LoadDocuments()
        End If
    End Sub

    Private Sub LoadFilters()
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()
            Dim roleID As Integer = Session("RoleID")
            Dim deptID As Integer = 0
            If Session("DeptID") IsNot Nothing Then deptID = Session("DeptID")
            Dim userID As Integer = Session("UserID")

            ' Load Departments
            If roleID = 5 OrElse roleID = 6 OrElse roleID = 7 Then
                Dim cmdDept As New SqlCommand("SELECT DeptID, DeptName FROM Departments WHERE DeptID = @DeptID", con)
                cmdDept.Parameters.AddWithValue("@DeptID", deptID)
                Dim daDept As New SqlDataAdapter(cmdDept)
                Dim dtDept As New DataTable()
                daDept.Fill(dtDept)
                ddlDept.DataSource = dtDept
                ddlDept.DataTextField = "DeptName"
                ddlDept.DataValueField = "DeptID"
                ddlDept.DataBind()
                ddlDept.Items.Insert(0, New ListItem("All Departments", ""))
            Else
                Dim daDept As New SqlDataAdapter("SELECT DeptID, DeptName FROM Departments", con)
                Dim dtDept As New DataTable()
                daDept.Fill(dtDept)
                ddlDept.DataSource = dtDept
                ddlDept.DataTextField = "DeptName"
                ddlDept.DataValueField = "DeptID"
                ddlDept.DataBind()
                ddlDept.Items.Insert(0, New ListItem("All Departments", ""))
            End If

            ' Load Programs
            If roleID = 5 OrElse roleID = 6 OrElse roleID = 7 Then
                Dim cmdProg As New SqlCommand("SELECT ProgramID, ProgramName FROM Programs WHERE DeptID = @DeptID ORDER BY ProgramName", con)
                cmdProg.Parameters.AddWithValue("@DeptID", deptID)
                Dim daProg As New SqlDataAdapter(cmdProg)
                Dim dtProg As New DataTable()
                daProg.Fill(dtProg)
                ddlProgram.DataSource = dtProg
                ddlProgram.DataTextField = "ProgramName"
                ddlProgram.DataValueField = "ProgramID"
                ddlProgram.DataBind()
                ddlProgram.Items.Insert(0, New ListItem("All Programs", ""))
            Else
                Dim daProg As New SqlDataAdapter("SELECT ProgramID, ProgramName FROM Programs ORDER BY ProgramName", con)
                Dim dtProg As New DataTable()
                daProg.Fill(dtProg)
                ddlProgram.DataSource = dtProg
                ddlProgram.DataTextField = "ProgramName"
                ddlProgram.DataValueField = "ProgramID"
                ddlProgram.DataBind()
                ddlProgram.Items.Insert(0, New ListItem("All Programs", ""))
            End If

            ' Load Categories
            Dim daCat As New SqlDataAdapter("SELECT CategoryID, CategoryName FROM Categories", con)
            Dim dtCat As New DataTable()
            daCat.Fill(dtCat)
            ddlCategory.DataSource = dtCat
            ddlCategory.DataTextField = "CategoryName"
            ddlCategory.DataValueField = "CategoryID"
            ddlCategory.DataBind()
            ddlCategory.Items.Insert(0, New ListItem("All Categories", ""))

            ' Load Academic Years — scoped by role (Fix 4)
            Dim yearQuery As String
            Dim yearCmd As New SqlCommand()
            yearCmd.Connection = con

            If roleID = 7 Then
                ' Staff — only years from documents they have access to
                yearQuery = "
                    SELECT DISTINCT AcademicYear
                    FROM Documents
                    WHERE AcademicYear IS NOT NULL
                    AND IsDeleted = 0
                    AND DocumentID IN (
                        SELECT DocumentID FROM Document_Access WHERE UserID = @UserID
                    )
                    ORDER BY AcademicYear DESC"
                yearCmd.CommandText = yearQuery
                yearCmd.Parameters.AddWithValue("@UserID", userID)
            ElseIf roleID = 5 OrElse roleID = 6 Then
                ' Dept Head / Liaison — only years from their department's documents
                yearQuery = "
                    SELECT DISTINCT d.AcademicYear
                    FROM Documents d
                    WHERE d.AcademicYear IS NOT NULL
                    AND d.IsDeleted = 0
                    AND d.DocumentID IN (
                        SELECT dp.DocumentID
                        FROM Document_Programs dp
                        INNER JOIN Programs p ON dp.ProgramID = p.ProgramID
                        WHERE p.DeptID = @DeptID
                    )
                    ORDER BY d.AcademicYear DESC"
                yearCmd.CommandText = yearQuery
                yearCmd.Parameters.AddWithValue("@DeptID", deptID)
            Else
                ' Dean / VD / Quality Office — all years
                yearQuery = "
                    SELECT DISTINCT AcademicYear
                    FROM Documents
                    WHERE AcademicYear IS NOT NULL
                    AND IsDeleted = 0
                    ORDER BY AcademicYear DESC"
                yearCmd.CommandText = yearQuery
            End If

            Dim daYear As New SqlDataAdapter(yearCmd)
            Dim dtYear As New DataTable()
            daYear.Fill(dtYear)
            ddlYear.DataSource = dtYear
            ddlYear.DataTextField = "AcademicYear"
            ddlYear.DataValueField = "AcademicYear"
            ddlYear.DataBind()
            ddlYear.Items.Insert(0, New ListItem("All Years", ""))

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub LoadDocuments()
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()

            Dim roleID As Integer = Session("RoleID")
            Dim userID As Integer = Session("UserID")
            Dim deptID As Integer = 0
            If Session("DeptID") IsNot Nothing Then deptID = Session("DeptID")

            Dim search As String = txtSearch.Text.Trim()
            Dim filterDept As String = ddlDept.SelectedValue
            Dim filterProgram As String = ddlProgram.SelectedValue
            Dim filterCategory As String = ddlCategory.SelectedValue
            Dim filterYear As String = ddlYear.SelectedValue

            Dim query As String = "
                SELECT
                    d.DocumentID AS DocID,
                    d.DocumentName AS DocName,
                    (
                        SELECT STRING_AGG(DeptName, ', ')
                        FROM (
                            SELECT DISTINCT dept2.DeptName
                            FROM Document_Programs dp2
                            INNER JOIN Programs p2 ON dp2.ProgramID = p2.ProgramID
                            INNER JOIN Departments dept2 ON p2.DeptID = dept2.DeptID
                            WHERE dp2.DocumentID = d.DocumentID
                        ) AS UniqueDepts
                    ) AS Department,
                    (
                        SELECT STRING_AGG(p3.ProgramName, '<br/>')
                        FROM Document_Programs dp3
                        INNER JOIN Programs p3 ON dp3.ProgramID = p3.ProgramID
                        WHERE dp3.DocumentID = d.DocumentID
                    ) AS Program,
                    c.CategoryName AS Category,
                    u.FullName AS UploadedBy,
                    CONVERT(VARCHAR, d.UploadDate, 107) AS UploadDate,
                    d.AcademicYear,
                    d.IsPublic,
                    d.CurrentVersion
                FROM Documents d
                LEFT JOIN Categories c ON d.CategoryID = c.CategoryID
                LEFT JOIN Users u ON d.UploadedBy = u.UserID
                WHERE d.IsDeleted = 0
            "

            ' Role-based filtering (Fix 2 — guard for deptID > 0)
            If roleID = 7 Then
                query &= " AND d.DocumentID IN (
                    SELECT DocumentID FROM Document_Access
                    WHERE UserID = @UserID
                )"
            ElseIf roleID = 5 OrElse roleID = 6 Then
                If deptID > 0 Then
                    query &= " AND d.DocumentID IN (
                        SELECT dp4.DocumentID
                        FROM Document_Programs dp4
                        INNER JOIN Programs p4 ON dp4.ProgramID = p4.ProgramID
                        WHERE p4.DeptID = @DeptID
                    )"
                End If
            End If

            ' Search filter
            If search <> "" Then
                query &= " AND (d.DocumentName LIKE @Search 
               OR d.ExtractedText LIKE @Search)"
            End If

            ' Department filter
            If filterDept <> "" Then
                query &= " AND d.DocumentID IN (
                    SELECT dp5.DocumentID
                    FROM Document_Programs dp5
                    INNER JOIN Programs p5 ON dp5.ProgramID = p5.ProgramID
                    WHERE p5.DeptID = @FilterDept
                )"
            End If

            ' Program filter
            If filterProgram <> "" Then
                query &= " AND d.DocumentID IN (
                    SELECT DocumentID FROM Document_Programs
                    WHERE ProgramID = @FilterProgram
                )"
            End If

            ' Category filter
            If filterCategory <> "" Then
                query &= " AND d.CategoryID = @FilterCategory"
            End If

            ' Year filter
            If filterYear <> "" Then
                query &= " AND d.AcademicYear = @FilterYear"
            End If

            query &= " ORDER BY d.UploadDate DESC"

            Dim cmd As New SqlCommand(query, con)

            If roleID = 7 Then
                cmd.Parameters.AddWithValue("@UserID", userID)
            ElseIf roleID = 5 OrElse roleID = 6 Then
                If deptID > 0 Then
                    cmd.Parameters.AddWithValue("@DeptID", deptID)
                End If
            End If

            If search <> "" Then cmd.Parameters.AddWithValue("@Search", "%" & search & "%")
            If filterDept <> "" Then cmd.Parameters.AddWithValue("@FilterDept", filterDept)
            If filterProgram <> "" Then cmd.Parameters.AddWithValue("@FilterProgram", filterProgram)
            If filterCategory <> "" Then cmd.Parameters.AddWithValue("@FilterCategory", filterCategory)
            If filterYear <> "" Then cmd.Parameters.AddWithValue("@FilterYear", filterYear)

            Dim da As New SqlDataAdapter(cmd)
            Dim dt As New DataTable()
            da.Fill(dt)

            ' Total count
            Dim totalDocs As Integer = dt.Rows.Count
            lblTotalDocs.Text = totalDocs.ToString()

            ' Pagination
            If ViewState("CurrentPage") IsNot Nothing Then
                currentPage = ViewState("CurrentPage")
            End If

            Dim totalPages As Integer = Math.Ceiling(totalDocs / pageSize)
            Dim fromRow As Integer = (currentPage - 1) * pageSize
            Dim toRow As Integer = Math.Min(fromRow + pageSize, totalDocs)

            lblPageFrom.Text = If(totalDocs = 0, "0", (fromRow + 1).ToString())
            lblPageTo.Text = toRow.ToString()
            lblPageTotal.Text = totalDocs.ToString()

            btnPrev.Enabled = currentPage > 1
            btnNext.Enabled = currentPage < totalPages

            ' Get page data
            Dim pagedDt As DataTable = dt.Clone()
            For i As Integer = fromRow To toRow - 1
                pagedDt.ImportRow(dt.Rows(i))
            Next

            repDocuments.DataSource = pagedDt
            repDocuments.DataBind()

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    ' Loads versions per document row for the dropdown
    Private Function GetDocumentVersions(docID As Integer) As DataTable
        Dim dt As New DataTable()
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()
            Dim cmd As New SqlCommand("
            SELECT
                MAX(VersionID) AS VersionID,
                N'v' + CAST(VersionNumber AS NVARCHAR) AS VersionLabel,
                MAX(FilePath) AS FilePath
            FROM Document_Versions
            WHERE DocumentID = @DocID
            AND IsFileVersion = 1
            AND IsDeleted = 0
            GROUP BY VersionNumber
            ORDER BY VersionNumber DESC
        ", con)
            cmd.Parameters.AddWithValue("@DocID", docID)
            Dim da As New SqlDataAdapter(cmd)
            da.Fill(dt)
        Catch ex As Exception
        Finally
            con.Close()
        End Try
        Return dt
    End Function

    ' Binds versions dropdown for each row
    Protected Sub repDocuments_ItemDataBound(sender As Object, e As RepeaterItemEventArgs)
        If e.Item.ItemType = ListItemType.Item OrElse e.Item.ItemType = ListItemType.AlternatingItem Then
            Dim row As DataRowView = e.Item.DataItem
            Dim ddlVersion As DropDownList = e.Item.FindControl("ddlVersion")
            If ddlVersion IsNot Nothing Then
                Dim docID As Integer = row("DocID")
                Dim versionsDt As DataTable = GetDocumentVersions(docID)
                ddlVersion.DataSource = versionsDt
                ddlVersion.DataTextField = "VersionLabel"
                ddlVersion.DataValueField = "VersionID"
                ddlVersion.DataBind()
                If ddlVersion.Items.Count = 0 Then
                    ddlVersion.Items.Add(New ListItem("v1", "0"))
                End If
            End If
        End If
    End Sub

    Protected Sub ddlDept_SelectedIndexChanged(sender As Object, e As EventArgs)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()
            Dim roleID As Integer = Session("RoleID")
            Dim deptID As Integer = 0
            If Session("DeptID") IsNot Nothing Then deptID = Session("DeptID")
            Dim selectedDept As String = ddlDept.SelectedValue

            Dim cmd As New SqlCommand()
            cmd.Connection = con

            ' If "All Departments" selected AND restricted role, fall back to their own dept
            If selectedDept = "" AndAlso (roleID = 5 OrElse roleID = 6 OrElse roleID = 7) Then
                cmd.CommandText = "SELECT ProgramID, ProgramName FROM Programs WHERE DeptID = @DeptID ORDER BY ProgramName"
                cmd.Parameters.AddWithValue("@DeptID", deptID)
            ElseIf selectedDept = "" Then
                ' Dean / VD / Quality Office — show all programs
                cmd.CommandText = "SELECT ProgramID, ProgramName FROM Programs ORDER BY ProgramName"
            Else
                cmd.CommandText = "SELECT ProgramID, ProgramName FROM Programs WHERE DeptID = @DeptID ORDER BY ProgramName"
                cmd.Parameters.AddWithValue("@DeptID", selectedDept)
            End If

            Dim daProg As New SqlDataAdapter(cmd)
            Dim dtProg As New DataTable()
            daProg.Fill(dtProg)
            ddlProgram.DataSource = dtProg
            ddlProgram.DataTextField = "ProgramName"
            ddlProgram.DataValueField = "ProgramID"
            ddlProgram.DataBind()
            ddlProgram.Items.Insert(0, New ListItem("All Programs", ""))

            ViewState("CurrentPage") = 1
            currentPage = 1
            LoadDocuments()

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Protected Sub btnSearch_Click(sender As Object, e As EventArgs)
        ViewState("CurrentPage") = 1
        currentPage = 1
        LoadDocuments()
    End Sub

    ' Fix 1 — Clear resets programs back to role-appropriate list
    Protected Sub btnClear_Click(sender As Object, e As EventArgs)
        txtSearch.Text = ""
        ddlDept.SelectedIndex = 0
        ddlCategory.SelectedIndex = 0
        ddlYear.SelectedIndex = 0
        ddlDept_SelectedIndexChanged(Nothing, Nothing)
        ViewState("CurrentPage") = 1
        currentPage = 1
        LoadDocuments()
    End Sub

    Protected Sub btnPrev_Click(sender As Object, e As EventArgs)
        If ViewState("CurrentPage") IsNot Nothing Then
            currentPage = ViewState("CurrentPage")
        End If
        If currentPage > 1 Then
            currentPage -= 1
            ViewState("CurrentPage") = currentPage
        End If
        LoadDocuments()
    End Sub

    Protected Sub btnNext_Click(sender As Object, e As EventArgs)
        If ViewState("CurrentPage") IsNot Nothing Then
            currentPage = ViewState("CurrentPage")
        End If
        currentPage += 1
        ViewState("CurrentPage") = currentPage
        LoadDocuments()
    End Sub

    ' Fix 3 — Handle View button click to redirect to DocView
    Protected Sub repDocuments_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
        If e.CommandName = "ViewDoc" Then
            Response.Redirect("DocView.aspx?id=" & e.CommandArgument)
        End If
    End Sub

    Public Function GetDeptBadgeClass(dept As String) As String
        Return "badge badge-blue"
    End Function

End Class