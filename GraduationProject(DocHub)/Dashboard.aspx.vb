Imports System.Configuration
Imports System.Data.SqlClient
Imports System.Drawing

Public Class Dashboard
    Inherits System.Web.UI.Page

    Private Function GetConnection() As SqlConnection
        Return New SqlConnection(ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString)
    End Function

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If

        If Not IsPostBack Then
            Dim roleID As Integer = Session("RoleID")
            Dim userID As Integer = Session("UserID")
            Dim deptID As Integer = 0
            If Session("DeptID") IsNot Nothing AndAlso Session("DeptID") IsNot DBNull.Value Then
                deptID = Session("DeptID")
            End If

            LoadWelcome(userID, roleID)
            LoadStatistics(roleID, userID, deptID)
            LoadDepartmentsOverview(roleID, deptID)
            LoadRecentDocuments(roleID, userID, deptID)
            LoadNotifications(userID)
        End If

    End Sub

    Private Sub LoadWelcome(userID As Integer, roleID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            Dim query As String = "
                SELECT u.FullName, r.RoleName
                FROM Users u
                INNER JOIN Roles r ON u.RoleID = r.RoleID
                WHERE u.UserID = @UserID
            "
            Dim cmd As New SqlCommand(query, con)
            cmd.Parameters.AddWithValue("@UserID", userID)

            con.Open()
            Dim dr As SqlDataReader = cmd.ExecuteReader()

            If dr.Read() Then
                Dim fullName As String = dr("FullName").ToString()
                lblUserName.Text = "Dr. " & fullName
            End If

            dr.Close()
        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub LoadStatistics(roleID As Integer, userID As Integer, deptID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()

            If roleID = 7 Then
                ' Hide panels for staff
                pnlStatDept.Visible = False
                pnlStatUsers.Visible = False
                pnlDeptOverview.Visible = False

                ' Staff — only their own documents via Document_Access
                Dim cmdDocs As New SqlCommand("
                    SELECT COUNT(DISTINCT DocumentID)
                    FROM Document_Access
                    WHERE UserID = @UserID
                ", con)
                cmdDocs.Parameters.AddWithValue("@UserID", userID)
                lblTotalDoc.Text = cmdDocs.ExecuteScalar().ToString()

                Dim cmdTasks As New SqlCommand("
                    SELECT COUNT(*) FROM Task_Assignees
                    WHERE UserID = @UserID AND Status = 'Pending'
                ", con)
                cmdTasks.Parameters.AddWithValue("@UserID", userID)
                lblActiveTasks.Text = cmdTasks.ExecuteScalar().ToString()

            ElseIf roleID = 5 OrElse roleID = 6 Then
                ' Dept Head or Liaison Officer

                Dim cmdDocs As New SqlCommand("
                    SELECT COUNT(DISTINCT d.DocumentID)
                    FROM Documents d
                    WHERE d.IsDeleted = 0
                    AND d.DocumentID IN (
                        SELECT dp.DocumentID
                        FROM Document_Programs dp
                        INNER JOIN Programs p ON dp.ProgramID = p.ProgramID
                        WHERE p.DeptID = @DeptID
                    )
                ", con)
                cmdDocs.Parameters.AddWithValue("@DeptID", deptID)
                lblTotalDoc.Text = cmdDocs.ExecuteScalar().ToString()

                Dim cmdTasks As New SqlCommand("
                    SELECT COUNT(*) FROM Task_Assignees ta
                    INNER JOIN Users u ON ta.UserID = u.UserID
                    WHERE u.DeptID = @DeptID AND ta.Status = 'Pending'
                ", con)
                cmdTasks.Parameters.AddWithValue("@DeptID", deptID)
                lblActiveTasks.Text = cmdTasks.ExecuteScalar().ToString()

                Dim cmdUsers As New SqlCommand("
                    SELECT COUNT(*) FROM Users WHERE DeptID = @DeptID
                ", con)
                cmdUsers.Parameters.AddWithValue("@DeptID", deptID)
                lblTotalUsers.Text = cmdUsers.ExecuteScalar().ToString()

                Dim cmdDept As New SqlCommand("SELECT COUNT(*) FROM Departments", con)
                lblDeptNum.Text = cmdDept.ExecuteScalar().ToString()

            Else
                ' Dean, Vice Dean, VD Quality, Quality Office

                Dim cmdDept As New SqlCommand("SELECT COUNT(*) FROM Departments", con)
                lblDeptNum.Text = cmdDept.ExecuteScalar().ToString()

                Dim cmdDocs As New SqlCommand("SELECT COUNT(*) FROM Documents WHERE IsDeleted = 0", con)
                lblTotalDoc.Text = cmdDocs.ExecuteScalar().ToString()

                Dim cmdTasks As New SqlCommand("SELECT COUNT(*) FROM Task_Assignees WHERE Status='Pending'", con)
                lblActiveTasks.Text = cmdTasks.ExecuteScalar().ToString()

                Dim cmdUsers As New SqlCommand("SELECT COUNT(*) FROM Users", con)
                lblTotalUsers.Text = cmdUsers.ExecuteScalar().ToString()

            End If

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub LoadDepartmentsOverview(roleID As Integer, deptID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()

            If roleID = 7 Then
                pnlDeptOverview.Visible = False
                Return
            End If

            ' No more DeptID joins — everything via subqueries
            Dim query As String = "
                SELECT
                    d.DeptName,
                    COUNT(DISTINCT p.ProgramID) AS ProgramsNum,
                    ISNULL((
                        SELECT COUNT(DISTINCT dp.DocumentID)
                        FROM Document_Programs dp
                        INNER JOIN Programs p2 ON dp.ProgramID = p2.ProgramID
                        INNER JOIN Documents doc ON dp.DocumentID = doc.DocumentID
                        WHERE p2.DeptID = d.DeptID AND doc.IsDeleted = 0
                    ), 0) AS DocNum,
                    ISNULL((
                        SELECT COUNT(DISTINCT tp.TaskID)
                        FROM Task_Programs tp
                        INNER JOIN Programs p3 ON tp.ProgramID = p3.ProgramID
                        WHERE p3.DeptID = d.DeptID
                    ), 0) AS ActiveTasksNum,
                    ISNULL(u.FullName, 'No Liaison') AS LiaisonName
                FROM Departments d
                LEFT JOIN Programs p ON d.DeptID = p.DeptID
                LEFT JOIN Users u ON d.DeptID = u.DeptID AND u.RoleID = 6
            "

            Dim da As New SqlDataAdapter()
            Dim dt As New DataTable()

            If roleID = 5 OrElse roleID = 6 Then
                query &= " WHERE d.DeptID = @DeptID GROUP BY d.DeptName, d.DeptID, u.FullName"
                Dim cmd As New SqlCommand(query, con)
                cmd.Parameters.AddWithValue("@DeptID", deptID)
                da = New SqlDataAdapter(cmd)
            Else
                query &= " GROUP BY d.DeptName, d.DeptID, u.FullName"
                da = New SqlDataAdapter(query, con)
            End If

            da.Fill(dt)
            repDeptOverView.DataSource = dt
            repDeptOverView.DataBind()

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub LoadRecentDocuments(roleID As Integer, userID As Integer, deptID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()

            Dim da As New SqlDataAdapter()
            Dim dt As New DataTable()

            If roleID = 7 Then
                ' Staff — only documents they have access to via Document_Access
                Dim cmd As New SqlCommand("
                    SELECT TOP 5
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
                        ) AS DocDept,
                        d.CurrentVersion AS DocVersion
                    FROM Documents d
                    INNER JOIN Document_Access da2 ON d.DocumentID = da2.DocumentID
                    WHERE da2.UserID = @UserID AND d.IsDeleted = 0
                    ORDER BY d.UploadDate DESC
                ", con)
                cmd.Parameters.AddWithValue("@UserID", userID)
                da = New SqlDataAdapter(cmd)

            ElseIf roleID = 5 OrElse roleID = 6 Then
                ' Dept Head or Liaison — only their department via Document_Programs
                Dim cmd As New SqlCommand("
                    SELECT TOP 5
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
                        ) AS DocDept,
                        d.CurrentVersion AS DocVersion
                    FROM Documents d
                    WHERE d.IsDeleted = 0
                    AND d.DocumentID IN (
                        SELECT dp.DocumentID
                        FROM Document_Programs dp
                        INNER JOIN Programs p ON dp.ProgramID = p.ProgramID
                        WHERE p.DeptID = @DeptID
                    )
                    ORDER BY d.UploadDate DESC
                ", con)
                cmd.Parameters.AddWithValue("@DeptID", deptID)
                da = New SqlDataAdapter(cmd)

            Else
                ' Everyone else — all documents
                da = New SqlDataAdapter("
                    SELECT TOP 5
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
                        ) AS DocDept,
                        d.CurrentVersion AS DocVersion
                    FROM Documents d
                    WHERE d.IsDeleted = 0
                    ORDER BY d.UploadDate DESC
                ", con)
            End If

            da.Fill(dt)
            repRecentDoc.DataSource = dt
            repRecentDoc.DataBind()

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub

    Private Sub LoadNotifications(userID As Integer)
        Dim con As SqlConnection = GetConnection()
        Try
            con.Open()

            Dim cmd As New SqlCommand("
            SELECT TOP 5
                n.Message AS MessText,
                n.CreatedAt AS MessTime,
                n.IsRead
            FROM Notifications n
            WHERE n.AssigneeID = @UserID
            ORDER BY n.CreatedAt DESC
        ", con)
            cmd.Parameters.AddWithValue("@UserID", userID)

            Dim da As New SqlDataAdapter(cmd)
            Dim dt As New DataTable()
            da.Fill(dt)

            Repeater1.DataSource = dt
            Repeater1.DataBind()

        Catch ex As Exception
            Response.Write(ex.Message)
        Finally
            con.Close()
        End Try
    End Sub
End Class