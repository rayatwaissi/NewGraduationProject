Imports System.Data.SqlClient
Imports System.Configuration

Public Class DocLibrary
    Inherits System.Web.UI.Page

    Dim con As New SqlConnection(ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString)
    Dim currentPage As Integer = 1
    Dim pageSize As Integer = 10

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
        Try
            con.Open()
            Dim roleID As Integer = Session("RoleID")
            Dim deptID As Integer = Session("DeptID")

            ' Load Departments
            Dim deptQuery As String
            If roleID = 5 OrElse roleID = 6 Then
                ' Only their department
                deptQuery = "SELECT DeptID, DeptName FROM Departments WHERE DeptID = @DeptID"
                Dim cmdDept As New SqlCommand(deptQuery, con)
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
                deptQuery = "SELECT DeptID, DeptName FROM Departments"
                Dim daDept As New SqlDataAdapter(deptQuery, con)
                Dim dtDept As New DataTable()
                daDept.Fill(dtDept)
                ddlDept.DataSource = dtDept
                ddlDept.DataTextField = "DeptName"
                ddlDept.DataValueField = "DeptID"
                ddlDept.DataBind()
                ddlDept.Items.Insert(0, New ListItem("All Departments", ""))
            End If

            ' Load Programs
            Dim progQuery As String
            If roleID = 5 OrElse roleID = 6 Then
                progQuery = "SELECT ProgramID, ProgramName FROM Programs WHERE DeptID = @DeptID"
                Dim cmdProg As New SqlCommand(progQuery, con)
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
                Dim daProg As New SqlDataAdapter("SELECT ProgramID, ProgramName FROM Programs", con)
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

            ' Load Academic Years
            Dim daYear As New SqlDataAdapter("SELECT DISTINCT AcademicYear FROM Documents WHERE AcademicYear IS NOT NULL ORDER BY AcademicYear DESC", con)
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
        Try
            con.Open()

            Dim roleID As Integer = Session("RoleID")
            Dim userID As Integer = Session("UserID")
            Dim deptID As Integer = Session("DeptID")

            Dim search As String = txtSearch.Text.Trim()
            Dim filterDept As String = ddlDept.SelectedValue
            Dim filterProgram As String = ddlProgram.SelectedValue
            Dim filterCategory As String = ddlCategory.SelectedValue
            Dim filterYear As String = ddlYear.SelectedValue

            Dim query As String = "
                SELECT
                    d.DocumentID AS DocID,
                    d.DocumentName AS DocName,
                    dept.DeptName AS Department,
                    p.ProgramName AS Program,
                    c.CategoryName AS Category,
                    u.FullName AS UploadedBy,
                    CONVERT(VARCHAR, d.UploadDate, 107) AS UploadDate,
                    d.AcademicYear,
                    d.IsPublic
                FROM Documents d
                LEFT JOIN Departments dept ON d.DeptID = dept.DeptID
                LEFT JOIN Programs p ON d.ProgramID = p.ProgramID
                LEFT JOIN Categories c ON d.CategoryID = c.CategoryID
                LEFT JOIN Users u ON d.UploadedBy = u.UserID
                WHERE d.IsDeleted = 0
            "

            ' Role-based filtering
            If roleID = 7 Then
                ' Staff — only documents they have access to
                query &= " AND d.DocumentID IN (
                    SELECT UploadedDocID FROM Task_Assignees
                    WHERE UserID = @UserID AND UploadedDocID IS NOT NULL
                )"
            ElseIf roleID = 5 OrElse roleID = 6 Then
                ' Dept Head or Liaison — only their department
                query &= " AND d.DeptID = @DeptID"
            End If

            ' Search filter
            If search <> "" Then
                query &= " AND d.DocumentName LIKE @Search"
            End If

            ' Dept filter
            If filterDept <> "" Then
                query &= " AND d.DeptID = @FilterDept"
            End If

            ' Program filter
            If filterProgram <> "" Then
                query &= " AND d.ProgramID = @FilterProgram"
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
                cmd.Parameters.AddWithValue("@DeptID", deptID)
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

            ' Add AccessLevel column
            pagedDt.Columns.Add("AccessLevel", GetType(String))
            For Each row As DataRow In pagedDt.Rows
                If row("IsPublic") = True Then
                    row("AccessLevel") = "Public"
                Else
                    row("AccessLevel") = "Restricted"
                End If
            Next

            repDocuments.DataSource = pagedDt
            repDocuments.DataBind()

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

    Protected Sub btnClear_Click(sender As Object, e As EventArgs)
        txtSearch.Text = ""
        ddlDept.SelectedIndex = 0
        ddlProgram.SelectedIndex = 0
        ddlCategory.SelectedIndex = 0
        ddlYear.SelectedIndex = 0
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

    Protected Sub repDocuments_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
    End Sub

    Public Function GetDeptBadgeClass(dept As String) As String
        Return "badge badge-blue"
    End Function

End Class