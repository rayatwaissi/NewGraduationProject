Imports System.Data.SqlClient
Imports System.Configuration
Imports System.Net.Mail
Imports System.Net
Public Class Dashboard
    Inherits System.Web.UI.Page

    Dim con As New SqlConnection(ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString)

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If

        If Not IsPostBack Then
            CheckAndSendReminders()   ' ← أضيفيها أول شي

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
        Try
            Dim con2 As New SqlConnection(ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString)
            Dim query As String = "
                SELECT u.FullName, r.RoleName
                FROM Users u
                INNER JOIN Roles r ON u.RoleID = r.RoleID
                WHERE u.UserID = @UserID
            "
            Dim cmd As New SqlCommand(query, con2)
            cmd.Parameters.AddWithValue("@UserID", userID)

            con2.Open()
            Dim dr As SqlDataReader = cmd.ExecuteReader()

            If dr.Read() Then
                Dim fullName As String = dr("FullName").ToString()
                Dim firstName As String = fullName.Split(" ")(0)

                lblUserName.Text = "Dr. " & fullName
            End If

            dr.Close()
            con2.Close()

        Catch ex As Exception
            Response.Write(ex.Message)
        End Try
    End Sub

    Private Sub LoadStatistics(roleID As Integer, userID As Integer, deptID As Integer)
        Try
            con.Open()

            If roleID = 7 Then
                ' Hide panels for staff
                pnlStatDept.Visible = False
                pnlStatUsers.Visible = False
                pnlDeptOverview.Visible = False

                ' Staff — only their own documents and active tasks
                Dim cmdDocs As New SqlCommand("
                    SELECT COUNT(DISTINCT d.DocumentID)
                    FROM Documents d
                    INNER JOIN Task_Assignees ta ON d.DocumentID = ta.UploadedDocID
                    WHERE ta.UserID = @UserID AND d.IsDeleted = 0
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
                    SELECT COUNT(*) FROM Documents
                    WHERE DeptID = @DeptID AND IsDeleted = 0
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
        Try
            con.Open()

            If roleID = 7 Then
                ' Staff — hide departments overview
                pnlDeptOverview.Visible = False
                Return
            End If

            Dim query As String = "
                SELECT
                    d.DeptName,
                    COUNT(DISTINCT p.ProgramID) AS ProgramsNum,
                    COUNT(DISTINCT doc.DocumentID) AS DocNum,
                    COUNT(DISTINCT ta.TaskID) AS ActiveTasksNum,
                    ISNULL(u.FullName, 'No Liaison') AS LiaisonName
                FROM Departments d
                LEFT JOIN Programs p ON d.DeptID = p.DeptID
                LEFT JOIN Documents doc ON d.DeptID = doc.DeptID AND doc.IsDeleted = 0
                LEFT JOIN Users u ON d.DeptID = u.DeptID AND u.RoleID = 6
                LEFT JOIN Document_Tasks ta ON d.DeptID = ta.DeptID
            "

            Dim da As New SqlDataAdapter()
            Dim dt As New DataTable()

            If roleID = 5 OrElse roleID = 6 Then
                ' Only their department
                query &= " WHERE d.DeptID = @DeptID GROUP BY d.DeptName, u.FullName"
                Dim cmd As New SqlCommand(query, con)
                cmd.Parameters.AddWithValue("@DeptID", deptID)
                da = New SqlDataAdapter(cmd)
            Else
                ' All departments
                query &= " GROUP BY d.DeptName, u.FullName"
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
        Try
            con.Open()

            Dim da As New SqlDataAdapter()
            Dim dt As New DataTable()

            If roleID = 7 Then
                ' Staff — only documents they have access to via Task_Assignees
                Dim cmd As New SqlCommand("
                    SELECT TOP 5
                        d.DocumentName AS DocName,
                        dept.DeptName AS DocDept,
                        d.CurrentVersion AS DocVersion
                    FROM Documents d
                    INNER JOIN Departments dept ON d.DeptID = dept.DeptID
                    INNER JOIN Task_Assignees ta ON d.DocumentID = ta.UploadedDocID
                    WHERE ta.UserID = @UserID AND d.IsDeleted = 0
                    ORDER BY d.UploadDate DESC
                ", con)
                cmd.Parameters.AddWithValue("@UserID", userID)
                da = New SqlDataAdapter(cmd)

            ElseIf roleID = 5 OrElse roleID = 6 Then
                ' Dept Head or Liaison — only their department
                Dim cmd As New SqlCommand("
                    SELECT TOP 5
                        d.DocumentName AS DocName,
                        dept.DeptName AS DocDept,
                        d.CurrentVersion AS DocVersion
                    FROM Documents d
                    INNER JOIN Departments dept ON d.DeptID = dept.DeptID
                    WHERE d.DeptID = @DeptID AND d.IsDeleted = 0
                    ORDER BY d.UploadDate DESC
                ", con)
                cmd.Parameters.AddWithValue("@DeptID", deptID)
                da = New SqlDataAdapter(cmd)

            Else
                ' Everyone else — all documents
                da = New SqlDataAdapter("
                    SELECT TOP 5
                        d.DocumentName AS DocName,
                        dept.DeptName AS DocDept,
                        d.CurrentVersion AS DocVersion
                    FROM Documents d
                    INNER JOIN Departments dept ON d.DeptID = dept.DeptID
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
        Try
            con.Open()

            Dim cmd As New SqlCommand("
                SELECT TOP 5
                    n.Message AS MessText,
                    n.CreatedAt AS MessTime,
                    n.IsRead
                FROM Notifications n
                WHERE n.UserID = @UserID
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
    Private Sub CheckAndSendReminders()
        Dim userID = CInt(Session("UserID"))
        Dim connStr = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString

        Using cn As New SqlConnection(connStr)
            cn.Open()
            Dim cmd As New SqlCommand("
            SELECT ta.TaskID, ta.UserID AS AssigneeID, dt.RequestedDocName,
                   dt.Deadline, dt.ReminderEvery, dt.ReminderUnit,
                   dt.CreatedAt, dt.CreatedBy
            FROM Task_Assignees ta
            JOIN Document_Tasks dt ON dt.TaskID = ta.TaskID
            WHERE ta.UserID = @uid
              AND ta.Status = 'Pending'
              AND dt.ReminderEvery IS NOT NULL
              AND NOT EXISTS (
                  SELECT 1 FROM Notifications n
                  WHERE n.AssigneeID = ta.UserID
                    AND n.UserID = dt.CreatedBy
                    AND n.[Type] = 'Reminder'
                    AND CAST(n.CreatedAt AS DATE) = CAST(GETDATE() AS DATE)
                    AND n.Message LIKE '%' + dt.RequestedDocName + '%'
              )
              AND (
                  CASE dt.ReminderUnit
                      WHEN 'hour' THEN DATEADD(HOUR, dt.ReminderEvery, dt.CreatedAt)
                      WHEN 'day'  THEN DATEADD(DAY,  dt.ReminderEvery, dt.CreatedAt)
                      WHEN 'week' THEN DATEADD(WEEK, dt.ReminderEvery, dt.CreatedAt)
                  END <= GETDATE()
              )", cn)
            cmd.Parameters.AddWithValue("@uid", userID)

            Dim dt As New DataTable()
            dt.Load(cmd.ExecuteReader())

            For Each row As DataRow In dt.Rows
                Dim taskName = row("RequestedDocName").ToString()
                Dim deadline = CDate(row("Deadline"))
                Dim createdBy = CInt(row("CreatedBy"))
                Dim msg = $"Reminder: Task ""{taskName}"" is still pending. Deadline: {deadline:dd/MM/yyyy}"

                ' حفظ الإشعار في DB
                Dim cmdN As New SqlCommand(
                "INSERT INTO Notifications (UserID, AssigneeID, Message, Type, IsRead, CreatedAt)
                 VALUES (@uid, @aid, @msg, 'Reminder', 0, GETDATE())", cn)
                cmdN.Parameters.AddWithValue("@uid", createdBy)
                cmdN.Parameters.AddWithValue("@aid", userID)
                cmdN.Parameters.AddWithValue("@msg", msg)
                cmdN.ExecuteNonQuery()

                ' إرسال إيميل
                SendReminderEmail(userID, taskName, deadline)
            Next
        End Using
    End Sub

    Private Sub SendReminderEmail(userID As Integer, taskName As String, deadline As Date)
        Try
            Dim email As String = ""
            Dim fullName As String = ""

            Dim connStr = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString
            Using cn2 As New SqlConnection(connStr)
                Dim cmd As New SqlCommand(
                    "SELECT Email, FullName FROM Users WHERE UserID = @uid", cn2)
                cmd.Parameters.AddWithValue("@uid", userID)
                cn2.Open()
                Using reader = cmd.ExecuteReader()
                    If reader.Read() Then
                        email = reader("Email").ToString()
                        fullName = reader("FullName").ToString()
                    End If
                End Using
            End Using

            If email = "" Then Return

            Dim mail As New MailMessage()
            mail.From = New MailAddress("rayatwaissi12@gmail.com", "DocHub")
            mail.To.Add(email)
            mail.Subject = $"Reminder: Task ""{taskName}"" is still pending"
            mail.IsBodyHtml = True
            mail.Body = $"
            <div style='font-family:sans-serif;padding:20px;'>
                <h3 style='color:#0a2241;'>Hello {fullName},</h3>
                <p>This is a reminder that the following task is still pending:</p>
                <table style='border-collapse:collapse;width:100%;'>
                    <tr><td style='padding:8px;font-weight:bold;'>Task:</td>
                        <td style='padding:8px;'>{taskName}</td></tr>
                    <tr style='background:#f5f5f5;'><td style='padding:8px;font-weight:bold;'>Deadline:</td>
                        <td style='padding:8px;'>{deadline:dd/MM/yyyy}</td></tr>
                </table>
                <p style='color:#888;margin-top:20px;'>DocHub System</p>
            </div>"

            Dim smtp As New SmtpClient("smtp.gmail.com", 587)
            smtp.EnableSsl = True
            smtp.Credentials = New NetworkCredential("rayatwaissi12@gmail.com", "clzz mzpt qhay ubvy")
            smtp.Send(mail)

        Catch ex As Exception
            System.Diagnostics.Debug.WriteLine("Reminder Email Error: " & ex.Message)
        End Try
    End Sub

End Class