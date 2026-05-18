Imports System.Data
Imports System.IO

Public Class upload
    Inherits System.Web.UI.Page

    ' ============================================================
    '  Page Load
    ' ============================================================
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If

        If Not IsPostBack Then
            LoadCategories()
            LoadAcademicYears()
            LoadDepartments()
            LoadPersonList("")
        End If
    End Sub

    ' ============================================================
    '  تحميل القوائم
    ' ============================================================
    Private Sub LoadCategories()
        Dim sql As String = "SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName"
        Dim dt As DataTable = DB.GetData(sql)
        ddlCategory.DataSource = dt
        ddlCategory.DataTextField = "CategoryName"
        ddlCategory.DataValueField = "CategoryID"
        ddlCategory.DataBind()
        ddlCategory.Items.Insert(0, New ListItem("-- Select Category --", "0"))
    End Sub

    Private Sub LoadAcademicYears()
        Dim currentYear As Integer = Date.Now.Year
        For i As Integer = currentYear - 4 To currentYear + 2
            Dim label As String = i.ToString() & "-" & (i + 1).ToString()
            ddlAcademicYear.Items.Add(New ListItem(label, label))
        Next
        Dim currentLabel As String = currentYear.ToString() & "-" & (currentYear + 1).ToString()
        ddlAcademicYear.SelectedValue = currentLabel
    End Sub

    Private Sub LoadDepartments()
        Dim sql As String = "SELECT DeptID AS DeptCode, DeptName FROM Departments ORDER BY DeptName"
        Dim dt As DataTable = DB.GetData(sql)
        repDepts.DataSource = dt
        repDepts.DataBind()
    End Sub

    Private Sub LoadPersonList(search As String)
        Dim sql As String
        Dim params As New Dictionary(Of String, Object)

        If String.IsNullOrEmpty(search) Then
            sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,
                          r.RoleName AS PersonRole
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
                   ORDER BY u.FullName"
        Else
            sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,
                          r.RoleName AS PersonRole
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
                   WHERE u.FullName LIKE @Search
                   ORDER BY u.FullName"
            params.Add("@Search", "%" & search & "%")
        End If

        Dim dt As DataTable = DB.GetData(sql, params)
        repPersonList.DataSource = dt
        repPersonList.DataBind()
    End Sub

    ' ============================================================
    '  البحث داخل الـ Popup
    ' ============================================================
    Protected Sub txtPersonSearch_TextChanged(sender As Object, e As EventArgs) Handles txtPersonSearch.TextChanged
        LoadPersonList(txtPersonSearch.Text.Trim())
        upPersonSearch.Update()
        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "showPopup",
            "document.getElementById('addPersonPopup').style.display='flex';", True)
    End Sub

    ' ============================================================
    '  فتح الـ Popup
    ' ============================================================
    Protected Sub btnAddPerson_Click(sender As Object, e As EventArgs) Handles btnAddPerson.Click
        LoadPersonList("")
        upPersonSearch.Update()
        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "showPopup",
            "document.getElementById('addPersonPopup').style.display='flex';", True)
    End Sub

    ' ============================================================
    '  إضافة شخص للـ Access List (Session مؤقت)
    ' ============================================================
    Protected Sub btnPopupAdd_Click(sender As Object, e As EventArgs) Handles btnPopupAdd.Click
        Dim personName As String = hfSelectedPerson.Value
        Dim personRole As String = hfSelectedRole.Value

        If Not String.IsNullOrEmpty(personName) Then
            Dim accessList As DataTable = GetAccessListFromSession()

            Dim exists As Boolean = False
            For Each row As DataRow In accessList.Rows
                If row("PersonName").ToString() = personName Then
                    exists = True
                    Exit For
                End If
            Next

            If Not exists Then
                Dim newRow As DataRow = accessList.NewRow()
                newRow("PersonName") = personName
                newRow("PersonRole") = personRole
                newRow("AccessLevel") = "View Only"
                accessList.Rows.Add(newRow)
                Session("AccessList") = accessList
            End If

            repAccessList.DataSource = Session("AccessList")
            repAccessList.DataBind()
        End If

        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "closePopup",
            "document.getElementById('addPersonPopup').style.display='none';", True)
    End Sub

    ' ============================================================
    '  تحديث Liaisons عند تغيير الأقسام
    ' ============================================================
    Protected Sub Page_PreRender(sender As Object, e As EventArgs) Handles Me.PreRender
        Dim selectedDepts As String = hfSelectedDepts.Value
        If Not String.IsNullOrEmpty(selectedDepts) Then
            LoadLiaisonsForDepts(selectedDepts)
        Else
            repLiaison.DataSource = Nothing
            repLiaison.DataBind()
        End If
    End Sub

    Private Sub LoadLiaisonsForDepts(deptIds As String)
        Dim ids() As String = deptIds.Split(",")
        Dim safeIds As New List(Of String)
        For Each id As String In ids
            Dim trimmed As String = id.Trim()
            If IsNumeric(trimmed) Then safeIds.Add(trimmed)
        Next

        If safeIds.Count = 0 Then Return

        Dim safeDeptIds As String = String.Join(",", safeIds)

        Dim sql As String = "
            SELECT u.FullName  AS LiaisonName,
                   r.RoleName  AS LiaisonRole,
                   d.DeptName  AS DeptCode
            FROM   Users u
            INNER JOIN Departments d ON u.DeptID = d.DeptID
            LEFT  JOIN Roles       r ON u.RoleID = r.RoleID
            WHERE  d.DeptID IN (" & safeDeptIds & ")
            ORDER BY d.DeptName, u.FullName"

        Dim dt As DataTable = DB.GetData(sql)
        repLiaison.DataSource = dt
        repLiaison.DataBind()
        upLiaison.Update()
    End Sub

    ' ============================================================
    '  Cancel
    ' ============================================================
    Protected Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Session.Remove("AccessList")
        Response.Redirect("Dashboard.aspx")
    End Sub

    ' ============================================================
    '  Upload — الحفظ الرئيسي
    ' ============================================================
    Protected Sub btnUpload_Click(sender As Object, e As EventArgs) Handles btnUpload.Click

        ' 1. تحقق من الحقول
        If Not fuDocument.HasFile Then
            ShowError("Please select a file to upload.")
            Return
        End If
        If txtDocName.Text.Trim() = "" Then
            ShowError("Document name is required.")
            Return
        End If
        If ddlCategory.SelectedValue = "0" Then
            ShowError("Please select a category.")
            Return
        End If

        ' 2. احفظ الملف
        Dim uploadsFolder As String = Server.MapPath("~/Uploads/")
        If Not Directory.Exists(uploadsFolder) Then Directory.CreateDirectory(uploadsFolder)

        Dim fileExt As String = Path.GetExtension(fuDocument.FileName).ToLower()
        Dim uniqueName As String = Guid.NewGuid().ToString() & fileExt
        Dim fullPath As String = Path.Combine(uploadsFolder, uniqueName)
        Dim relativePath As String = "~/Uploads/" & uniqueName

        Try
            fuDocument.SaveAs(fullPath)
        Catch ex As Exception
            ShowError("File save failed: " & ex.Message)
            Return
        End Try

        ' 3. احفظ في Documents باستخدام ExecuteWithID
        Dim uploadedBy As Integer = CInt(Session("UserID"))
        Dim categoryID As Integer = CInt(ddlCategory.SelectedValue)
        Dim academicYear As String = ddlAcademicYear.SelectedValue
        Dim deptID As Object = If(Session("DeptID") IsNot Nothing AndAlso
                                  Session("DeptID").ToString() <> "",
                                  CObj(CInt(Session("DeptID"))), DBNull.Value)

        Dim sqlDoc As String = "
            INSERT INTO Documents
                (DocumentName, FileType, FilePath, DeptID, CategoryID,
                 AcademicYear, Description, UploadedBy, IsPublic, IsDeleted, CurrentVersion)
            VALUES
                (@DocName, @FileType, @FilePath, @DeptID, @CategoryID,
                 @AcademicYear, @Description, @UploadedBy, 0, 0, 1)"

        Dim paramsDoc As New Dictionary(Of String, Object) From {
            {"@DocName", txtDocName.Text.Trim()},
            {"@FileType", fileExt.TrimStart(".")},
            {"@FilePath", relativePath},
            {"@DeptID", deptID},
            {"@CategoryID", categoryID},
            {"@AcademicYear", academicYear},
            {"@Description", txtDescription.Text.Trim()},
            {"@UploadedBy", uploadedBy}
        }

        Dim newDocID As Integer = 0
        Try
            newDocID = DB.ExecuteWithID(sqlDoc, paramsDoc)
        Catch ex As Exception
            ShowError("Database error: " & ex.Message)
            Return
        End Try

        ' 4. احفظ الـ Access List
        If Session("AccessList") IsNot Nothing Then
            Dim accessList As DataTable = CType(Session("AccessList"), DataTable)

            If accessList.Rows.Count > 0 Then

                Dim sqlTask As String = "
                    INSERT INTO Document_Tasks
                        (RequestedDocName, DeptID, CategoryID, CreatedBy, CreatedAt)
                    VALUES
                        (@DocName, @DeptID, @CategoryID, @CreatedBy, GETDATE())"

                Dim paramsTask As New Dictionary(Of String, Object) From {
                    {"@DocName", txtDocName.Text.Trim()},
                    {"@DeptID", deptID},
                    {"@CategoryID", categoryID},
                    {"@CreatedBy", uploadedBy}
                }

                Dim taskID As Integer = DB.ExecuteWithID(sqlTask, paramsTask)

                For Each row As DataRow In accessList.Rows
                    Dim personName As String = row("PersonName").ToString()
                    Dim accessLevel As String = row("AccessLevel").ToString()

                    Dim dtUser As DataTable = DB.GetData(
                        "SELECT UserID FROM Users WHERE FullName = @Name",
                        New Dictionary(Of String, Object) From {{"@Name", personName}})

                    If dtUser.Rows.Count = 0 Then Continue For

                    Dim assigneeUserID As Integer = CInt(dtUser.Rows(0)("UserID"))

                    Dim canDownload As Integer = If(accessLevel = "View + Download" OrElse
                                                    accessLevel = "Full Access", 1, 0)
                    Dim canEdit As Integer = If(accessLevel = "Full Access", 1, 0)
                    Dim canUpload As Integer = If(accessLevel = "Full Access", 1, 0)
                    Dim canDelete As Integer = If(accessLevel = "Full Access", 1, 0)

                    Dim sqlAssign As String = "
                        INSERT INTO Task_Assignees
                            (TaskID, UserID, CanRead, CanUpload, CanEdit,
                             CanDownload, CanDelete, Status, UploadedDocID)
                        VALUES
                            (@TaskID, @UserID, 1, @CanUpload, @CanEdit,
                             @CanDownload, @CanDelete, 'Pending', @DocID)"

                    Dim paramsAssign As New Dictionary(Of String, Object) From {
                        {"@TaskID", taskID},
                        {"@UserID", assigneeUserID},
                        {"@CanUpload", canUpload},
                        {"@CanEdit", canEdit},
                        {"@CanDownload", canDownload},
                        {"@CanDelete", canDelete},
                        {"@DocID", newDocID}
                    }

                    DB.Execute(sqlAssign, paramsAssign)
                Next
            End If
        End If

        ' 5. نظّف وحوّل
        Session.Remove("AccessList")
        Response.Redirect("Dashboard.aspx?uploaded=1")
    End Sub

    ' ============================================================
    '  Helpers
    ' ============================================================
    Private Function GetAccessListFromSession() As DataTable
        If Session("AccessList") IsNot Nothing Then
            Return CType(Session("AccessList"), DataTable)
        End If
        Dim dt As New DataTable()
        dt.Columns.Add("PersonName", GetType(String))
        dt.Columns.Add("PersonRole", GetType(String))
        dt.Columns.Add("AccessLevel", GetType(String))
        Session("AccessList") = dt
        Return dt
    End Function

    Private Sub ShowError(msg As String)
        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "showError",
            "alert('" & msg.Replace("'", "\'") & "');", True)
    End Sub

End Class
