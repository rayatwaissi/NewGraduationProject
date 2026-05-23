Imports System.Data.SqlClient
Imports System.Configuration

Public Class CommonBar
    Inherits System.Web.UI.MasterPage

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If

        If Not IsPostBack Then
            LoadUserInfo()
            SetNavigationUrls()
        End If

    End Sub

    Private Sub SetNavigationUrls()
        lnkDashboard.NavigateUrl = "~/Dashboard.aspx"
        lnkDocLib.NavigateUrl = "~/DocLibrary.aspx"
        lnkUpload.NavigateUrl = "~/upload.aspx"
        lnkTrack.NavigateUrl = "~/TrackTask.aspx"
        lnknewRequest.NavigateUrl = "~/NewTask.aspx"
        lnkNotifications.NavigateUrl = "~/Notifications.aspx"
        lnkmyTask.NavigateUrl = "~/MyTask.aspx"
        lnkUsers.NavigateUrl = "~/Users.aspx"
        lnkRecycleBin.NavigateUrl = "~/RecycleBin.aspx"
    End Sub

    Private Sub LoadUserInfo()
        Try
            Dim connStr As String = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString
            Using conn As New SqlConnection(connStr)
                Dim query As String = "
                    SELECT u.FullName, r.RoleName, r.RoleID
                    FROM Users u
                    INNER JOIN Roles r ON u.RoleID = r.RoleID
                    WHERE u.UserID = @UserID
                "
                Using cmd As New SqlCommand(query, conn)
                    cmd.Parameters.AddWithValue("@UserID", Session("UserID"))
                    conn.Open()
                    Dim dr As SqlDataReader = cmd.ExecuteReader()

                    If dr.Read() Then
                        Dim fullName As String = dr("FullName").ToString()
                        Dim roleName As String = dr("RoleName").ToString()
                        Dim roleID As Integer = dr("RoleID")

                        ' Set name and role labels
                        lblname.Text = fullName
                        lblURole.Text = roleName

                        ' Save role in session
                        Session("RoleID") = roleID
                        Session("RoleName") = roleName

                        ' Apply role-based visibility
                        ApplyRoleVisibility(roleID)
                    End If

                    dr.Close()
                End Using
            End Using

        Catch ex As Exception
            Response.Write(ex.Message)
        End Try
    End Sub

    Private Sub ApplyRoleVisibility(roleID As Integer)
        ' Hide sensitive items by default
        UploadD.Visible = False
        TrackTask.Visible = False
        NewTask.Visible = False
        users.Visible = False

        Select Case roleID
            Case 1, 2, 3 ' Dean, Vice Dean, Vice Dean Quality Affairs
                UploadD.Visible = True
                TrackTask.Visible = True
                NewTask.Visible = True
                users.Visible = False

            Case 4 ' Quality Office
                UploadD.Visible = True
                TrackTask.Visible = True
                NewTask.Visible = True
                users.Visible = True

            Case 5, 6 ' Department Head, Quality Liaison Officer
                UploadD.Visible = True
                TrackTask.Visible = True
                NewTask.Visible = True
                users.Visible = False

            Case 7 ' Staff
                UploadD.Visible = False
                TrackTask.Visible = False
                NewTask.Visible = False
                users.Visible = False

        End Select
    End Sub

    Protected Sub btnSignOut_Click(sender As Object, e As EventArgs) Handles btnSignOut.Click
        Session.Clear()
        Session.Abandon()
        Response.Redirect("Login.aspx")
    End Sub

End Class