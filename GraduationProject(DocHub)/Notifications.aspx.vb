Imports System.Configuration
Imports System.Data
Imports System.Data.SqlClient

Public Class Notifications
    Inherits System.Web.UI.Page

    Private ReadOnly CS As String = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If Not IsPostBack Then
            LoadNotifications()
        End If
    End Sub

    Private Sub LoadNotifications()
        Dim userID = CInt(Session("UserID"))

        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand("
    SELECT n.NotificationID, n.Message, n.IsRead, n.[Type],
           CONVERT(VARCHAR(20), n.CreatedAt, 120) AS Time,
           u.FullName AS CreatedBy,
           CASE 
               WHEN dt.Deadline IS NULL THEN 'N/A'
               ELSE CONVERT(VARCHAR(10), dt.Deadline, 103)
           END AS TaskDeadline
    FROM Notifications n
    LEFT JOIN Users u ON u.UserID = n.UserID
    LEFT JOIN Document_Tasks dt ON n.Type = 'NewTask' AND dt.RequestedDocName = 
        (SELECT TOP 1 RequestedDocName FROM Document_Tasks 
         WHERE CreatedBy = n.UserID ORDER BY CreatedAt DESC)
    WHERE n.AssigneeID = @uid
       OR (n.UserID = @uid AND n.AssigneeID IS NULL)
    ORDER BY n.CreatedAt DESC", cn)
            cmd.Parameters.AddWithValue("@uid", userID)

            cn.Open()
            Dim dataTable As New DataTable()
            dataTable.Load(cmd.ExecuteReader())

            If dataTable.Rows.Count = 0 Then
                NoNotification_pnlEmpty.Visible = True
                Return
            End If

            rptNotifications.DataSource = dataTable
            rptNotifications.DataBind()

            Dim unread = dataTable.Select("IsRead = False").Length
            lblUnread.Text = unread & " Unread"
        End Using
    End Sub

    Protected Sub btnMarkAll_Click(sender As Object, e As EventArgs) Handles btnMarkAll.Click
        Dim userID = CInt(Session("UserID"))
        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand(
    "UPDATE Notifications SET IsRead = 1 
     WHERE AssigneeID = @uid 
        OR (UserID = @uid AND AssigneeID IS NULL)", cn)
            cmd.Parameters.AddWithValue("@uid", userID)
            cn.Open()
            cmd.ExecuteNonQuery()
        End Using
        LoadNotifications()
    End Sub

    Protected Sub btnView_Click(sender As Object, e As EventArgs)
        Dim btn As Button = CType(sender, Button)
        Dim notifID As Integer = CInt(btn.CommandArgument)

        Using cn As New SqlConnection(CS)
            cn.Open()
            Dim cmd As New SqlCommand("
    SELECT n.Message, n.IsRead, n.[Type],
           CONVERT(VARCHAR(20), n.CreatedAt, 120) AS Time,
           u.FullName AS CreatedBy,
           CASE 
               WHEN dt.Deadline IS NULL THEN 'N/A'
               ELSE CONVERT(VARCHAR(10), dt.Deadline, 103)
           END AS TaskDeadline
    FROM Notifications n
    LEFT JOIN Users u ON u.UserID = n.UserID
    LEFT JOIN Document_Tasks dt ON n.Type = 'NewTask' AND dt.RequestedDocName = 
        (SELECT TOP 1 RequestedDocName FROM Document_Tasks 
         WHERE CreatedBy = n.UserID ORDER BY CreatedAt DESC)
    WHERE n.NotificationID = @nid", cn)
            cmd.Parameters.AddWithValue("@nid", notifID)

            Using reader = cmd.ExecuteReader()
                If reader.Read() Then
                    lblPopupMessage.Text = reader("Message").ToString()
                    If reader("Type").ToString() = "NewTask" Then
                        lblDeadline.Text = reader("TaskDeadline").ToString()
                    Else
                        lblDeadline.Visible = False
                        ' أو إخفي الـ label والـ row كامل
                    End If
                    lblPopupFrom.Text = reader("CreatedBy").ToString()
                    lblPopupTime.Text = reader("Time").ToString()
                End If
            End Using

            Dim cmdUpdate As New SqlCommand(
                "UPDATE Notifications SET IsRead = 1 WHERE NotificationID = @nid", cn)
            cmdUpdate.Parameters.AddWithValue("@nid", notifID)
            cmdUpdate.ExecuteNonQuery()
        End Using

        pnlPopup.Visible = True
        LoadNotifications()
    End Sub

    Protected Sub btnClosePopup_Click(sender As Object, e As EventArgs) Handles btnClosePopup.Click
        pnlPopup.Visible = False
        Response.Redirect("Notifications.aspx")
    End Sub

End Class