Imports System.Configuration
Imports System.Data
Imports System.Data.SqlClient
Imports System.Security.Cryptography

Public Class WebForm1
    Inherits System.Web.UI.Page

    Private ReadOnly connStr As String =
        ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString

    ' ===================================================
    ' PAGE LOAD
    ' ===================================================
    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            LoadRoles()
            LoadDepartments()
            LoadUsers()
        End If
    End Sub

    ' ===================================================
    ' تحميل الـ Roles
    ' ===================================================
    Private Sub LoadRoles()
        Using conn As New SqlConnection(connStr)
            Dim cmd As New SqlCommand("SELECT RoleID, RoleName FROM Roles", conn)
            conn.Open()
            Dim dt As New DataTable()
            dt.Load(cmd.ExecuteReader())

            ddlRole.DataSource = dt
            ddlRole.DataTextField = "RoleName"
            ddlRole.DataValueField = "RoleID"
            ddlRole.DataBind()
            ddlRole.Items.Insert(0, New ListItem("-- Select Role --", ""))

            ddlFilterRole.DataSource = dt
            ddlFilterRole.DataTextField = "RoleName"
            ddlFilterRole.DataValueField = "RoleID"
            ddlFilterRole.DataBind()
            ddlFilterRole.Items.Insert(0, New ListItem("All Roles", ""))
        End Using
    End Sub

    ' ===================================================
    ' تحميل الـ Departments
    ' ===================================================
    Private Sub LoadDepartments()
        Using conn As New SqlConnection(connStr)
            Dim cmd As New SqlCommand("SELECT DeptID, DeptName FROM Departments", conn)
            conn.Open()
            Dim dt As New DataTable()
            dt.Load(cmd.ExecuteReader())

            ddlDepartment.DataSource = dt
            ddlDepartment.DataTextField = "DeptName"
            ddlDepartment.DataValueField = "DeptID"
            ddlDepartment.DataBind()
            ddlDepartment.Items.Insert(0, New ListItem("-- Select Department --", ""))

            ddlFilterDepartment.DataSource = dt
            ddlFilterDepartment.DataTextField = "DeptName"
            ddlFilterDepartment.DataValueField = "DeptID"
            ddlFilterDepartment.DataBind()
            ddlFilterDepartment.Items.Insert(0, New ListItem("All Departments", ""))
        End Using
    End Sub

    ' ===================================================
    ' تحميل المستخدمين في الجدول
    ' ===================================================
    Private Sub LoadUsers()
        Using conn As New SqlConnection(connStr)
            Dim sql As String = "
                SELECT u.UserID, u.FullName, u.Email, u.Status,
                       r.RoleName, d.DeptName AS DepartmentName
                FROM Users u
                LEFT JOIN Roles r       ON u.RoleID = r.RoleID
                LEFT JOIN Departments d ON u.DeptID  = d.DeptID
                WHERE 1=1
                AND u.UserID <> @currentUser"

            If txtSearch.Text.Trim() <> "" Then
                sql &= " AND (u.FullName LIKE @search OR u.Email LIKE @search)"
            End If
            If ddlFilterRole.SelectedValue <> "" Then
                sql &= " AND u.RoleID = @roleID"
            End If
            If ddlFilterDepartment.SelectedValue <> "" Then
                sql &= " AND u.DeptID = @deptID"
            End If

            Dim cmd As New SqlCommand(sql, conn)
            ' بعد
            Dim currentUserID As Integer = 0
            If Session("UserID") IsNot Nothing Then
                currentUserID = Convert.ToInt32(Session("UserID"))
            End If
            cmd.Parameters.AddWithValue("@currentUser", currentUserID)
            If txtSearch.Text.Trim() <> "" Then
                cmd.Parameters.AddWithValue("@search", "%" & txtSearch.Text.Trim() & "%")
            End If
            If ddlFilterRole.SelectedValue <> "" Then
                cmd.Parameters.AddWithValue("@roleID", ddlFilterRole.SelectedValue)
            End If
            If ddlFilterDepartment.SelectedValue <> "" Then
                cmd.Parameters.AddWithValue("@deptID", ddlFilterDepartment.SelectedValue)
            End If

            conn.Open()
            Dim dt As New DataTable()
            dt.Load(cmd.ExecuteReader())

            rptUsers.DataSource = dt
            rptUsers.DataBind()
            lblUsersCount.Text = dt.Rows.Count & " users"
        End Using
    End Sub

    ' ===================================================
    ' زر "+ Add New User" - يظهر/يخفي الـ Panel
    ' ===================================================
    Protected Sub btnShowAddUser_Click(sender As Object, e As EventArgs)
        ' تأكدي إنه في وضع إضافة (مش تعديل)
        hfEditUserID.Value = ""
        lblPanelTitle.Text = "➕ Add New User"
        btnAddUser.Text = "+ Add User"
        txtPassword.Visible = True
        pnlAddUser.Visible = Not pnlAddUser.Visible
    End Sub

    ' ===================================================
    ' زر "Add User / Save Changes"
    ' ===================================================
    Protected Sub BtnAddUser_Click(sender As Object, e As EventArgs)

        If hfEditUserID.Value <> "" Then
            ' ========== وضع التعديل ==========
            Dim userID As Integer = Convert.ToInt32(hfEditUserID.Value)

            If txtFullName.Text.Trim() = "" OrElse
               txtEmail.Text.Trim() = "" OrElse
               ddlRole.SelectedValue = "" Then
                Exit Sub
            End If

            Using conn As New SqlConnection(connStr)
                Dim cmd As New SqlCommand("
                    UPDATE Users
                    SET FullName = @name,
                        Email    = @email,
                        RoleID   = @role,
                        DeptID   = @dept
                    WHERE UserID = @id", conn)

                cmd.Parameters.AddWithValue("@name", txtFullName.Text.Trim())
                cmd.Parameters.AddWithValue("@email", txtEmail.Text.Trim())
                cmd.Parameters.AddWithValue("@role", ddlRole.SelectedValue)
                cmd.Parameters.AddWithValue("@id", userID)

                If ddlDepartment.SelectedValue = "" Then
                    cmd.Parameters.AddWithValue("@dept", DBNull.Value)
                Else
                    cmd.Parameters.AddWithValue("@dept", ddlDepartment.SelectedValue)
                End If

                conn.Open()
                cmd.ExecuteNonQuery()
            End Using

        Else
            ' ========== وضع الإضافة ==========
            If txtFullName.Text.Trim() = "" OrElse
               txtEmail.Text.Trim() = "" OrElse
               txtPassword.Text = "" OrElse
               ddlRole.SelectedValue = "" Then
                Exit Sub
            End If

            Using conn As New SqlConnection(connStr)
                Dim cmd As New SqlCommand("
                    INSERT INTO Users (FullName, Email, PasswordHash, RoleID, DeptID, Status)
                    VALUES (@name, @email, @pass, @role, @dept, 'Active')", conn)

                cmd.Parameters.AddWithValue("@name", txtFullName.Text.Trim())
                cmd.Parameters.AddWithValue("@email", txtEmail.Text.Trim())
                cmd.Parameters.AddWithValue("@pass", HashPassword(txtPassword.Text))
                cmd.Parameters.AddWithValue("@role", ddlRole.SelectedValue)

                If ddlDepartment.SelectedValue = "" Then
                    cmd.Parameters.AddWithValue("@dept", DBNull.Value)
                Else
                    cmd.Parameters.AddWithValue("@dept", ddlDepartment.SelectedValue)
                End If

                conn.Open()
                cmd.ExecuteNonQuery()
            End Using
        End If

        ' ========== Reset بعد الإضافة أو التعديل ==========
        ResetPanel()
        LoadUsers()
    End Sub

    ' ===================================================
    ' زر Cancel
    ' ===================================================
    Protected Sub btnCancelAdd_Click(sender As Object, e As EventArgs)
        ResetPanel()
    End Sub

    ' ===================================================
    ' Search
    ' ===================================================
    Protected Sub btnSearch_Click(sender As Object, e As EventArgs)
        LoadUsers()
    End Sub

    ' ===================================================
    ' أزرار الجدول (Edit / Deactivate / Activate)
    ' ===================================================
    Protected Sub rptUsers_ItemCommand(source As Object, e As RepeaterCommandEventArgs)

        If e.CommandName = "DeactivateUser" Then
            Dim userID As Integer = Convert.ToInt32(e.CommandArgument)
            Using conn As New SqlConnection(connStr)
                Dim cmd As New SqlCommand(
                    "UPDATE Users SET Status='Inactive' WHERE UserID=@id", conn)
                cmd.Parameters.AddWithValue("@id", userID)
                conn.Open()
                cmd.ExecuteNonQuery()
            End Using
            LoadUsers()

        ElseIf e.CommandName = "ActivateUser" Then
            Dim userID As Integer = Convert.ToInt32(e.CommandArgument)
            Using conn As New SqlConnection(connStr)
                Dim cmd As New SqlCommand(
                    "UPDATE Users SET Status='Active' WHERE UserID=@id", conn)
                cmd.Parameters.AddWithValue("@id", userID)
                conn.Open()
                cmd.ExecuteNonQuery()
            End Using
            LoadUsers()

        ElseIf e.CommandName = "EditUser" Then
            Dim userID As Integer = Convert.ToInt32(e.CommandArgument)

            ' 1. احفظي الـ ID في HiddenField
            hfEditUserID.Value = userID.ToString()

            ' 2. جيبي بيانات المستخدم وحطيها في الـ Panel
            Using conn As New SqlConnection(connStr)
                Dim cmd As New SqlCommand(
                    "SELECT FullName, Email, RoleID, DeptID FROM Users WHERE UserID = @id", conn)
                cmd.Parameters.AddWithValue("@id", userID)
                conn.Open()

                Dim dr As SqlDataReader = cmd.ExecuteReader()
                If dr.Read() Then
                    txtFullName.Text = dr("FullName").ToString()
                    txtEmail.Text = dr("Email").ToString()
                    ddlRole.SelectedValue = dr("RoleID").ToString()

                    If Not IsDBNull(dr("DeptID")) Then
                        ddlDepartment.SelectedValue = dr("DeptID").ToString()
                    Else
                        ddlDepartment.SelectedIndex = 0
                    End If
                End If
                dr.Close()
            End Using

            ' 3. غيري عنوان الـ Panel ونص الزر
            lblPanelTitle.Text = "✏️ Edit User"
            btnAddUser.Text = "💾 Save Changes"

            ' 4. اخفي حقل الباسورد (ما نغير الباسورد من هنا)
            txtPassword.Visible = False

            ' 5. أظهري الـ Panel
            pnlAddUser.Visible = True

            ' 6. Scroll للأعلى عشان يشوف الـ Panel
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "scroll",
                "window.scrollTo(0,0);", True)
        End If

    End Sub

    ' ===================================================
    ' Reset الـ Panel لوضع الإضافة
    ' ===================================================
    Private Sub ResetPanel()
        hfEditUserID.Value = ""
        lblPanelTitle.Text = "➕ Add New User"
        btnAddUser.Text = "+ Add User"
        txtPassword.Visible = True
        pnlAddUser.Visible = False
        ClearAddForm()
    End Sub

    ' ===================================================
    ' مسح حقول الـ Form
    ' ===================================================
    Private Sub ClearAddForm()
        txtFullName.Text = ""
        txtEmail.Text = ""
        txtPassword.Text = ""
        ddlRole.SelectedIndex = 0
        ddlDepartment.SelectedIndex = 0
    End Sub

    ' ===================================================
    ' Hash الباسورد
    ' ===================================================
    Private Function HashPassword(plainText As String) As String
        Using sha256 As SHA256 = SHA256.Create()
            Dim bytes As Byte() = sha256.ComputeHash(
                System.Text.Encoding.UTF8.GetBytes(plainText))
            Dim sb As New System.Text.StringBuilder()
            For Each b As Byte In bytes
                sb.Append(b.ToString("X2"))
            Next
            Return sb.ToString()
        End Using
    End Function

End Class