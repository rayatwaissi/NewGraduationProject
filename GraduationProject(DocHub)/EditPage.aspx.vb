Imports System.Data
Imports System.IO
Imports ExcelDataReader
Imports DocumentFormat.OpenXml.Packaging

Public Class EditPage
    Inherits System.Web.UI.Page

    Private Const ROLE_DEAN As Integer = 1
    Private Const ROLE_VICE_DEAN As Integer = 2
    Private Const ROLE_VICE_DEAN_QUALITY As Integer = 3
    Private Const ROLE_QUALITY_OFFICE As Integer = 4
    Private Const ROLE_DEPT_HEAD As Integer = 5
    Private Const ROLE_LIAISON As Integer = 6
    Private Const ROLE_STAFF As Integer = 7

    Private Property CurrentUserID As Integer
    Private Property CurrentRoleID As Integer
    Private Property CurrentDeptID As Integer
    Private Property CurrentDocID As Integer

    ' ============================================================
    '  Page Load
    ' ============================================================
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        If Session("UserID") Is Nothing Then Response.Redirect("Login.aspx")

        CurrentUserID = CInt(Session("UserID"))
        CurrentRoleID = CInt(Session("RoleID"))
        CurrentDeptID = If(Session("DeptID") IsNot Nothing AndAlso
                           Session("DeptID").ToString() <> "",
                           CInt(Session("DeptID")), 0)

        ' قراءة DocID
        Dim docIdStr As String = Request.QueryString("DocID")
        If String.IsNullOrEmpty(docIdStr) OrElse Not IsNumeric(docIdStr) Then
            Response.Redirect("Dashboard.aspx")
        End If
        CurrentDocID = CInt(docIdStr)

        ' قراءة AssigneeID إذا جاء من تاسك (اختياري)
        If Not IsPostBack Then
            Dim assigneeIdStr As String = Request.QueryString("AssigneeID")
            If Not String.IsNullOrEmpty(assigneeIdStr) AndAlso IsNumeric(assigneeIdStr) Then
                hfAssigneeID.Value = assigneeIdStr
            End If
        End If

        ' التحقق من صلاحية التعديل
        If Not CanEditDocument(CurrentDocID) Then Response.Redirect("Dashboard.aspx")

        ' إخفاء زر Add Person للـ Staff
        btnAddPerson.Visible = (CurrentRoleID <> ROLE_STAFF)

        If Not IsPostBack Then
            LoadCategories()
            LoadAcademicYears()
            LoadDepartments()
            LoadPersonList("")
            LoadDocumentInfo()
        End If

        If IsPostBack Then
            If ScriptManager1.IsInAsyncPostBack AndAlso
               ScriptManager1.AsyncPostBackSourceElementID = upLiaison.ClientID Then
                ' يتكفل بها upLiaison_Load
            Else
                RebuildLiaisonFromJSON()
            End If
            ScriptManager.RegisterStartupScript(Me, Me.GetType(),
                "restoreState", "setTimeout(pageLoad, 50);", True)
        End If

    End Sub

    ' ============================================================
    '  التحقق من صلاحية التعديل
    ' ============================================================
    Private Function CanEditDocument(docID As Integer) As Boolean
        If IsUpperManagement() Then Return True

        ' هو اللي رفع المستند
        Dim sql As String = "
        SELECT COUNT(*) FROM Documents
        WHERE DocumentID = @DocID AND UploadedBy = @UserID AND IsDeleted = 0"
        Dim params As New Dictionary(Of String, Object) From {
        {"@DocID", docID}, {"@UserID", CurrentUserID}
    }
        If CInt(DB.ExecuteScalar(sql, params)) > 0 Then Return True

        ' عنده صلاحية Edit في Document_Access
        Dim sql2 As String = "
        SELECT COUNT(*) FROM Document_Access
        WHERE DocumentID = @DocID AND UserID = @UserID
          AND AccessLevel IN ('Edit','Full','Full Access')"
        Dim params2 As New Dictionary(Of String, Object) From {
        {"@DocID", docID}, {"@UserID", CurrentUserID}
    }
        If CInt(DB.ExecuteScalar(sql2, params2)) > 0 Then Return True

        ' جاي من تاسك edit مرتبط بهاد المستند
        Dim sql3 As String = "
        SELECT COUNT(*) FROM Task_Assignees ta
        JOIN Document_Tasks dt ON ta.TaskID = dt.TaskID
        WHERE ta.UserID = @UserID
          AND ta.TargetDocumentID = @DocID
          AND ta.CanEdit = 1
          AND ta.Status <> 'Done'"
        Dim params3 As New Dictionary(Of String, Object) From {
        {"@DocID", docID}, {"@UserID", CurrentUserID}
    }
        If CInt(DB.ExecuteScalar(sql3, params3)) > 0 Then Return True

        ' هو اللي أنشأ التاسك اللي طلب الرفع لهاد المستند
        Dim sql4 As String = "
    SELECT COUNT(*) FROM Document_Tasks dt
    JOIN Task_Assignees ta ON dt.TaskID = ta.TaskID
    WHERE dt.CreatedBy = @UserID
      AND (ta.TargetDocumentID = @DocID
           OR ta.UploadedDocID = @DocID)"
        Dim params4 As New Dictionary(Of String, Object) From {
    {"@DocID", docID}, {"@UserID", CurrentUserID}
}
        If CInt(DB.ExecuteScalar(sql4, params4)) > 0 Then Return True
        Return False
    End Function

    ' ============================================================
    '  تحميل معلومات المستند
    ' ============================================================
    Private Sub LoadDocumentInfo()

        Dim sql As String = "
    SELECT d.DocumentID, d.DocumentName, d.CategoryID, d.AcademicYear,
           d.Description, d.CurrentVersion,
           dv.CreatedAt   AS LastEditedDate,
           ed.FullName    AS LastEditorName
    FROM Documents d
    LEFT JOIN Document_Versions dv
           ON dv.VersionID = (
               SELECT TOP 1 VersionID 
               FROM Document_Versions
               WHERE DocumentID = d.DocumentID
               ORDER BY CreatedAt DESC    
           )
    LEFT JOIN Users ed ON dv.EditedBy = ed.UserID
    WHERE d.DocumentID = @DocID AND d.IsDeleted = 0"

        Dim params As New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}}
        Dim dt As DataTable = DB.GetData(sql, params)

        If dt.Rows.Count = 0 Then Response.Redirect("Dashboard.aspx")

        Dim row As DataRow = dt.Rows(0)

        txtDocName.Text = row("DocumentName").ToString()
        txtDescription.Text = row("Description").ToString()

        If ddlCategory.Items.FindByValue(row("CategoryID").ToString()) IsNot Nothing Then
            ddlCategory.SelectedValue = row("CategoryID").ToString()
        End If
        If ddlAcademicYear.Items.FindByValue(row("AcademicYear").ToString()) IsNot Nothing Then
            ddlAcademicYear.SelectedValue = row("AcademicYear").ToString()
        End If

        lblCurrentlyEditing.Text = "Currently Editing : " & row("DocumentName").ToString()

        Dim lastEdited As String = "Not edited yet"
        Dim versionsCount As Integer = CInt(DB.ExecuteScalar(
    "SELECT COUNT(*) FROM Document_Versions WHERE DocumentID = @DocID",
    New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}}))

        If Not IsDBNull(row("LastEditedDate")) AndAlso Not IsDBNull(row("LastEditorName")) Then
            lastEdited = CDate(row("LastEditedDate")).ToString("dd MMM yyyy, hh:mm tt")
            lastEdited &= " by " & row("LastEditorName").ToString()
        End If

        lblLastEdited.Text = "Last Edited : " & lastEdited
        lblVersion.Text = "Version : " & row("CurrentVersion").ToString()

        LoadSelectedDepts()
        LoadSelectedPrograms()
        LoadCurrentAccessList()

    End Sub

    ' ============================================================
    '  تحميل الأقسام المحددة للمستند
    ' ============================================================
    Private Sub LoadSelectedDepts()

        Dim sql As String = "
            SELECT DISTINCT d.DeptID
            FROM Document_Programs dp
            INNER JOIN Programs     p ON dp.ProgramID = p.ProgramID
            INNER JOIN Departments  d ON p.DeptID     = d.DeptID
            WHERE dp.DocumentID = @DocID"

        Dim params As New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}}
        Dim dt As DataTable = DB.GetData(sql, params)

        Dim deptIds As New List(Of String)
        For Each row As DataRow In dt.Rows
            deptIds.Add(row("DeptID").ToString())
        Next

        If deptIds.Count > 0 Then
            hfSelectedDepts.Value = String.Join(",", deptIds)
            LoadProgramsByDepartments(hfSelectedDepts.Value)
            LoadLiaisonsForDepts(hfSelectedDepts.Value)
        End If

    End Sub

    ' ============================================================
    '  تحميل البرامج المحددة للمستند
    ' ============================================================
    Private Sub LoadSelectedPrograms()

        Dim sql As String = "
            SELECT ProgramID FROM Document_Programs
            WHERE DocumentID = @DocID"

        Dim params As New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}}
        Dim dt As DataTable = DB.GetData(sql, params)

        Dim programIds As New List(Of String)
        For Each row As DataRow In dt.Rows
            programIds.Add(row("ProgramID").ToString())
        Next

        If programIds.Count > 0 Then
            hfSelectedPrograms.Value = String.Join(",", programIds)
        End If

    End Sub

    ' ============================================================
    '  تحميل Access List الحالية
    ' ============================================================
    Private Sub LoadCurrentAccessList()
        Dim sql As String = "
        SELECT da.UserID    AS PersonID,
               u.FullName   AS PersonName,
               r.RoleName   AS PersonRole,
               d.DeptName,
               da.AccessLevel
        FROM Document_Access da
        INNER JOIN Users u ON da.UserID   = u.UserID
        LEFT  JOIN Roles r ON u.RoleID    = r.RoleID
        LEFT  JOIN Departments d ON u.DeptID = d.DeptID
        WHERE da.DocumentID = @DocID
        ORDER BY u.FullName"

        Dim params As New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}}
        Dim dt As DataTable = DB.GetData(sql, params)

        repAccessList.DataSource = dt
        repAccessList.DataBind()
    End Sub

    ' ============================================================
    '  تحميل القوائم الأساسية
    ' ============================================================
    Private Sub LoadCategories()
        Dim dt As DataTable = DB.GetData(
            "SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName")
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
    End Sub

    Private Sub LoadDepartments()
        Dim sql As String
        Dim params As New Dictionary(Of String, Object)

        If IsUpperManagement() OrElse CurrentRoleID = ROLE_LIAISON Then
            sql = "SELECT DeptID, DeptName FROM Departments ORDER BY DeptName"
        Else
            sql = "SELECT DeptID, DeptName FROM Departments WHERE DeptID = @DeptID"
            params.Add("@DeptID", CurrentDeptID)
        End If

        Dim dt As DataTable = DB.GetData(sql, params)
        repDepts.DataSource = dt
        repDepts.DataBind()
    End Sub

    ' ============================================================
    '  قائمة الأشخاص في الـ Popup
    ' ============================================================
    Private Sub LoadPersonList(search As String)

        Dim sql As String = ""
        Dim params As New Dictionary(Of String, Object)
        Dim term As String = "%" & search & "%"

        Select Case CurrentRoleID

            Case ROLE_DEAN, ROLE_VICE_DEAN, ROLE_VICE_DEAN_QUALITY, ROLE_QUALITY_OFFICE
                sql = "
                    SELECT u.UserID   AS PersonID,
                           u.FullName AS PersonName,
                           r.RoleName AS PersonRole,
                           d.DeptName
                    FROM Users u
                    LEFT JOIN Roles       r ON u.RoleID = r.RoleID
                    LEFT JOIN Departments d ON u.DeptID = d.DeptID
                    WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                      AND u.UserID <> @UID
                    ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case ROLE_LIAISON
                sql = "
                    SELECT u.UserID   AS PersonID,
                           u.FullName AS PersonName,
                           r.RoleName AS PersonRole,
                           d.DeptName
                    FROM Users u
                    LEFT JOIN Roles       r ON u.RoleID = r.RoleID
                    LEFT JOIN Departments d ON u.DeptID = d.DeptID
                    WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                      AND u.UserID <> @UID
                      AND (
                           u.RoleID = " & ROLE_LIAISON & "
                        OR (u.RoleID IN (" & ROLE_STAFF & "," & ROLE_DEPT_HEAD & ")
                            AND u.DeptID = " & CurrentDeptID & ")
                      )
                    ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case ROLE_DEPT_HEAD
                sql = "
                    SELECT u.UserID   AS PersonID,
                           u.FullName AS PersonName,
                           r.RoleName AS PersonRole,
                           d.DeptName
                    FROM Users u
                    LEFT JOIN Roles       r ON u.RoleID = r.RoleID
                    LEFT JOIN Departments d ON u.DeptID = d.DeptID
                    WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                      AND u.UserID <> @UID
                      AND u.RoleID = " & ROLE_STAFF & "
                      AND u.DeptID = " & CurrentDeptID & "
                    ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case Else
                repPersonList.DataSource = Nothing
                repPersonList.DataBind()
                Return

        End Select

        Dim dt As DataTable = DB.GetData(sql, params)
        repPersonList.DataSource = dt
        repPersonList.DataBind()

    End Sub

    Protected Sub txtPersonSearch_TextChanged(sender As Object, e As EventArgs)
        LoadPersonList(txtPersonSearch.Text)
        upPersonSearch.Update()
    End Sub

    ' ============================================================
    '  Liaisons بناءً على الأقسام
    ' ============================================================
    Private Sub LoadLiaisonsForDepts(deptIds As String)

        Dim ids() As String = deptIds.Split(",")
        Dim safeIds As New List(Of String)
        For Each id As String In ids
            Dim t As String = id.Trim()
            If IsNumeric(t) Then safeIds.Add(t)
        Next
        If safeIds.Count = 0 Then Return

        Dim safeDeptIds As String = String.Join(",", safeIds)
        Dim sql As String = ""

        Select Case CurrentRoleID
            Case ROLE_DEAN, ROLE_VICE_DEAN, ROLE_VICE_DEAN_QUALITY, ROLE_QUALITY_OFFICE
                sql = "
                SELECT u.UserID,
                       u.FullName AS LiaisonName,
                       r.RoleName AS LiaisonRole,
                       d.DeptName AS DeptCode
                FROM Users u
                INNER JOIN Departments d ON u.DeptID = d.DeptID
                LEFT  JOIN Roles       r ON u.RoleID = r.RoleID
                WHERE d.DeptID IN (" & safeDeptIds & ")
                  AND u.UserID NOT IN (
                      SELECT UserID FROM Document_Access WHERE DocumentID = " & CurrentDocID & "
                  )
                ORDER BY d.DeptName, u.FullName"

            Case ROLE_LIAISON
                sql = "
                SELECT u.UserID,
                       u.FullName AS LiaisonName,
                       r.RoleName AS LiaisonRole,
                       d.DeptName AS DeptCode
                FROM Users u
                INNER JOIN Departments d ON u.DeptID = d.DeptID
                LEFT  JOIN Roles       r ON u.RoleID = r.RoleID
                WHERE u.UserID <> " & CurrentUserID & "
                  AND u.UserID NOT IN (
                      SELECT UserID FROM Document_Access WHERE DocumentID = " & CurrentDocID & "
                  )
                  AND (
                      (u.RoleID = " & ROLE_LIAISON & " AND u.DeptID IN (" & safeDeptIds & "))
                   OR (u.RoleID IN (" & ROLE_STAFF & "," & ROLE_DEPT_HEAD & ")
                       AND u.DeptID = " & CurrentDeptID & "
                       AND " & CurrentDeptID & " IN (" & safeDeptIds & "))
                  )
                ORDER BY d.DeptName, u.FullName"

            Case ROLE_DEPT_HEAD
                sql = "
                SELECT u.UserID,
                       u.FullName AS LiaisonName,
                       r.RoleName AS LiaisonRole,
                       d.DeptName AS DeptCode
                FROM Users u
                INNER JOIN Departments d ON u.DeptID = d.DeptID
                LEFT  JOIN Roles       r ON u.RoleID = r.RoleID
                WHERE u.RoleID = " & ROLE_STAFF & "
                  AND u.DeptID = " & CurrentDeptID & "
                  AND u.UserID NOT IN (
                      SELECT UserID FROM Document_Access WHERE DocumentID = " & CurrentDocID & "
                  )
                ORDER BY u.FullName"

            Case Else
                repLiaison.DataSource = Nothing
                repLiaison.DataBind()
                upLiaison.Update()
                Return

        End Select

        Dim dt As DataTable = DB.GetData(sql)
        repLiaison.DataSource = dt
        repLiaison.DataBind()
        upLiaison.Update()

    End Sub

    ' ============================================================
    '  البرامج بناءً على الأقسام
    ' ============================================================
    Private Sub LoadProgramsByDepartments(deptIds As String)

        Dim ids() As String = deptIds.Split(",")
        Dim safeIds As New List(Of String)
        For Each id As String In ids
            Dim t As String = id.Trim()
            If IsNumeric(t) Then safeIds.Add(t)
        Next

        If safeIds.Count = 0 Then
            repPrograms.DataSource = Nothing
            repPrograms.DataBind()
            Return
        End If

        Dim sql As String = "
            SELECT p.ProgramID,
                   p.ProgramName,
                   d.DeptName
            FROM Programs    p
            INNER JOIN Departments d ON p.DeptID = d.DeptID
            WHERE p.DeptID IN (" & String.Join(",", safeIds) & ")
            ORDER BY d.DeptName, p.ProgramName"

        Dim dt As DataTable = DB.GetData(sql)
        repPrograms.DataSource = dt
        repPrograms.DataBind()

    End Sub

    ' ============================================================
    '  UpdatePanel — Liaisons
    ' ============================================================
    Protected Sub upLiaison_Load(sender As Object, e As EventArgs) Handles upLiaison.Load

        If Not ScriptManager1.IsInAsyncPostBack Then Return
        If ScriptManager1.AsyncPostBackSourceElementID <> upLiaison.ClientID Then Return

        Dim depts As String = Page.Request.Form("__EVENTARGUMENT")
        hfSelectedDepts.Value = depts

        If String.IsNullOrWhiteSpace(depts) Then
            repPrograms.DataSource = Nothing : repPrograms.DataBind()
            repLiaison.DataSource = Nothing : repLiaison.DataBind()
            upLiaison.Update()
            Return
        End If

        LoadProgramsByDepartments(depts)
        LoadLiaisonsForDepts(depts)
        ScriptManager.RegisterStartupScript(Me, Me.GetType(),
            "restore", "setTimeout(pageLoad, 50);", True)

    End Sub

    ' ============================================================
    '  إعادة بناء repLiaison بعد full postback
    ' ============================================================
    Private Sub RebuildLiaisonFromJSON()

        Dim json As String = hfLiaisonAccessJSON.Value
        If String.IsNullOrEmpty(json) OrElse json = "[]" Then
            repLiaison.DataSource = Nothing
            repLiaison.DataBind()
            upLiaison.Update()
            Return
        End If

        Try
            Dim items = Newtonsoft.Json.Linq.JArray.Parse(json)
            Dim dt As New DataTable()
            dt.Columns.Add("UserID")
            dt.Columns.Add("LiaisonName")
            dt.Columns.Add("LiaisonRole")
            dt.Columns.Add("DeptCode")
            For Each item In items
                Dim dr = dt.NewRow()
                dr("UserID") = item("PersonID").ToString()
                dr("LiaisonName") = If(item("PersonName") IsNot Nothing, item("PersonName").ToString(), "")
                dr("LiaisonRole") = If(item("PersonRole") IsNot Nothing, item("PersonRole").ToString(), "")
                dr("DeptCode") = ""
                dt.Rows.Add(dr)
            Next
            repLiaison.DataSource = dt
            repLiaison.DataBind()
            upLiaison.Update()
        Catch
            repLiaison.DataSource = Nothing
            repLiaison.DataBind()
            upLiaison.Update()
        End Try

    End Sub

    ' ============================================================
    '  Cancel
    ' ============================================================
    Protected Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Response.Redirect("Dashboard.aspx")
    End Sub

    ' ============================================================
    '  Save — الحفظ الرئيسي
    ' ============================================================
    Protected Sub btnUpload_Click(sender As Object, e As EventArgs) Handles btnUpload.Click

        ' تحقق من الحقول
        If txtDocName.Text.Trim() = "" OrElse ddlCategory.SelectedValue = "0" Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                "Swal.fire({icon:'warning',title:'Missing Fields',text:'Please fill in all required fields.',confirmButtonText:'OK'});", True)
            Return
        End If
        If hfSelectedDepts.Value.Trim() = "" Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one department.',confirmButtonText:'OK'});", True)
            Return
        End If
        If hfSelectedPrograms.Value.Trim() = "" Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one program.',confirmButtonText:'OK'});", True)
            Return
        End If

        ' ————————————————————————————
        '  الحالة أ: رُفع ملف → فيرجن جديد
        ' ————————————————————————————
        Dim newVersionID As Integer = 0

        If fuDocument.HasFile Then

            Dim allowedExt() As String = {".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".tiff", ".bmp"}
            Dim fileExt As String = Path.GetExtension(fuDocument.FileName).ToLower()

            If Not allowedExt.Contains(fileExt) Then
                ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                    "Swal.fire({icon:'warning',title:'Invalid File',text:'Only PDF, Word, and Excel files are allowed.',confirmButtonText:'OK'});", True)
                Return
            End If

            Dim uploadsFolder As String = Server.MapPath("~/Uploads/")
            If Not Directory.Exists(uploadsFolder) Then Directory.CreateDirectory(uploadsFolder)

            Dim uniqueName As String = Guid.NewGuid().ToString() & fileExt
            Dim fullPath As String = Path.Combine(uploadsFolder, uniqueName)
            Dim relativePath As String = "~/Uploads/" & uniqueName

            Try
                fuDocument.SaveAs(fullPath)
            Catch
                ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                    "Swal.fire({icon:'error',title:'Error',text:'File save failed.',confirmButtonText:'OK'});", True)
                Return
            End Try

            Dim extractedText As String = ExtractText(fullPath, fileExt)

            Try
                Dim sqlUpdate As String = "
                    UPDATE Documents
                    SET DocumentName   = @DocName,
                        CategoryID     = @CategoryID,
                        AcademicYear   = @AcademicYear,
                        Description    = @Description,
                        FilePath       = @FilePath,
                        FileType       = @FileType,
                        ExtractedText  = @ExtractedText,
                        CurrentVersion = CurrentVersion + 1,
UploadedBy     = @UploadedBy
                    WHERE DocumentID = @DocID"

                DB.Execute(sqlUpdate, New Dictionary(Of String, Object) From {
                    {"@DocName", txtDocName.Text.Trim()},
                    {"@CategoryID", CInt(ddlCategory.SelectedValue)},
                    {"@AcademicYear", ddlAcademicYear.SelectedValue},
                    {"@Description", txtDescription.Text.Trim()},
                    {"@FilePath", relativePath},
                    {"@FileType", fileExt.TrimStart(".")},
                    {"@ExtractedText", extractedText},
                    {"@UploadedBy", CurrentUserID},
                    {"@DocID", CurrentDocID}
                })

                Dim newVersion As Integer = GetCurrentVersion(CurrentDocID)
                ' tasnim
                Dim sqlVersion As String = "
                INSERT INTO Document_Versions
                    (DocumentID, VersionNumber, FilePath, EditedBy, EditComment, IsFileVersion, CreatedAt)
                VALUES
                    (@DocumentID, @VersionNumber, @FilePath, @EditedBy, @EditComment, 1, GETDATE());
                SELECT SCOPE_IDENTITY()"

                newVersionID = CInt(DB.ExecuteScalar(sqlVersion,
                New Dictionary(Of String, Object) From {
                    {"@DocumentID", CurrentDocID},
                    {"@VersionNumber", newVersion},
                    {"@FilePath", relativePath},
                    {"@EditedBy", CurrentUserID},
                    {"@EditComment", "New version uploaded"}
                }))

            Catch
                ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                    "Swal.fire({icon:'error',title:'Error',text:'Database error occurred.',confirmButtonText:'OK'});", True)
                Return
            End Try
        Else
            Try
                DB.Execute("
            UPDATE Documents
            SET DocumentName = @DocName,
                CategoryID   = @CategoryID,
                AcademicYear = @AcademicYear,
                Description  = @Description
            WHERE DocumentID = @DocID",
            New Dictionary(Of String, Object) From {
                {"@DocName", txtDocName.Text.Trim()},
                {"@CategoryID", CInt(ddlCategory.SelectedValue)},
                {"@AcademicYear", ddlAcademicYear.SelectedValue},
                {"@Description", txtDescription.Text.Trim()},
                {"@DocID", CurrentDocID}
            })

                ' نجيب الفيرجن الحالي والباث
                Dim currentVersion As Integer = GetCurrentVersion(CurrentDocID)
                Dim currentPath As String = DB.ExecuteScalar(
            "SELECT FilePath FROM Documents WHERE DocumentID = @DocID",
            New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}}).ToString()

                'tasnim
                ' نسجل مين عدل بدون ما نغير الفيرجن
                DB.Execute("
                    INSERT INTO Document_Versions
                        (DocumentID, VersionNumber, FilePath, EditedBy, EditComment, IsFileVersion, CreatedAt)
                    VALUES
                        (@DocumentID, @VersionNumber, @FilePath, @EditedBy, @EditComment, 0, GETDATE())",
            New Dictionary(Of String, Object) From {
                {"@DocumentID", CurrentDocID},
                {"@VersionNumber", currentVersion},
                {"@FilePath", currentPath},
                {"@EditedBy", CurrentUserID},
                {"@EditComment", "Metadata updated"}
            })

            Catch
                ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
            "Swal.fire({icon:'error',title:'Error',text:'Database error occurred.',confirmButtonText:'OK'});", True)
                Return
            End Try
        End If

        ' ————————————————————————————
        '  تحديث البرامج
        ' ————————————————————————————
        Try
            DB.Execute("DELETE FROM Document_Programs WHERE DocumentID = @DocID",
                New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}})

            For Each programID As String In hfSelectedPrograms.Value.Split(",")
                If IsNumeric(programID.Trim()) Then
                    DB.Execute("
                        INSERT INTO Document_Programs (DocumentID, ProgramID)
                        VALUES (@DocumentID, @ProgramID)",
                        New Dictionary(Of String, Object) From {
                            {"@DocumentID", CurrentDocID},
                            {"@ProgramID", CInt(programID.Trim())}
                        })
                End If
            Next
        Catch
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                "Swal.fire({icon:'error',title:'Error',text:'Program update failed.',confirmButtonText:'OK'});", True)
            Return
        End Try

        ' ————————————————————————————
        '  تحديث Access List
        ' ————————————————————————————
        Try
            DB.Execute("DELETE FROM Document_Access WHERE DocumentID = @DocID",
                New Dictionary(Of String, Object) From {{"@DocID", CurrentDocID}})

            ' الأشخاص المضافين يدوياً
            Dim manualJson As String = hfAccessListJSON.Value
            If Not String.IsNullOrEmpty(manualJson) AndAlso manualJson <> "[]" Then
                For Each item In Newtonsoft.Json.Linq.JArray.Parse(manualJson)
                    InsertDocumentAccess(CurrentDocID, CInt(item("PersonID")), item("AccessLevel").ToString())
                Next
            End If

            ' الـ Liaisons
            Dim liaisonJson As String = hfLiaisonAccessJSON.Value
            If Not String.IsNullOrEmpty(liaisonJson) AndAlso liaisonJson <> "[]" Then
                For Each item In Newtonsoft.Json.Linq.JArray.Parse(liaisonJson)
                    InsertDocumentAccess(CurrentDocID, CInt(item("PersonID")), item("AccessLevel").ToString())
                Next
            End If

        Catch
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
                "Swal.fire({icon:'error',title:'Error',text:'Access list update failed.',confirmButtonText:'OK'});", True)
            Return
        End Try

        ' ————————————————————————————
        '  تحديث التاسك إذا كان الإيديت جاي منه
        ' ————————————————————————————

        'tasnim
        If Not String.IsNullOrEmpty(hfAssigneeID.Value) Then
            If newVersionID > 0 Then
                DB.Execute("
            UPDATE Task_Assignees
            SET Status        = 'Done',
                UploadedDocID = @DocID,
                VersionID     = @VersionID,
                CompletedAt   = GETDATE()
            WHERE AssigneeID = @AssigneeID",
            New Dictionary(Of String, Object) From {
                {"@DocID", CurrentDocID},
                {"@VersionID", newVersionID},
                {"@AssigneeID", CInt(hfAssigneeID.Value)}
            })
            Else
                DB.Execute("
            UPDATE Task_Assignees
            SET Status        = 'Done',
                UploadedDocID = @DocID,
                CompletedAt   = GETDATE()
            WHERE AssigneeID = @AssigneeID",
            New Dictionary(Of String, Object) From {
                {"@DocID", CurrentDocID},
                {"@AssigneeID", CInt(hfAssigneeID.Value)}
            })
            End If
        End If
        ' ========== إرسال الإشعارات ==========
        Dim editorName As String = Session("FullName").ToString()
        SendNotifications(CurrentDocID, txtDocName.Text.Trim(), editorName,
                  hfAccessListJSON.Value, hfLiaisonAccessJSON.Value)

        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "saved",
    "Swal.fire({
        icon:'success',
        title:'Saved!',
        text:'Changes have been saved successfully.',
        confirmButtonText:'OK',
        confirmButtonColor:'#1f6fb2'
    }).then(function(result){
        if(result.isConfirmed){
            window.location.href='Dashboard.aspx';
        }
    });", True)

    End Sub

    ' ============================================================
    '  Helpers
    ' ============================================================
    Private Sub InsertDocumentAccess(docID As Integer, userID As Integer, accessLevel As String)
        Dim sqlCheck As String = "
            SELECT COUNT(*) FROM Document_Access
            WHERE DocumentID = @DocID AND UserID = @UserID"
        If CInt(DB.ExecuteScalar(sqlCheck, New Dictionary(Of String, Object) From {
            {"@DocID", docID}, {"@UserID", userID}})) > 0 Then Return

        DB.Execute("
            INSERT INTO Document_Access (DocumentID, UserID, AccessLevel)
            VALUES (@DocID, @UserID, @AccessLevel)",
            New Dictionary(Of String, Object) From {
                {"@DocID", docID},
                {"@UserID", userID},
                {"@AccessLevel", accessLevel}
            })
    End Sub

    Private Function GetCurrentVersion(docID As Integer) As Integer
        Dim result = DB.ExecuteScalar(
            "SELECT CurrentVersion FROM Documents WHERE DocumentID = @DocID",
            New Dictionary(Of String, Object) From {{"@DocID", docID}})
        Return If(result IsNot Nothing, CInt(result), 1)
    End Function

    Private Function IsUpperManagement() As Boolean
        Return CurrentRoleID = ROLE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN_QUALITY OrElse
               CurrentRoleID = ROLE_QUALITY_OFFICE
    End Function

    Private Function ExtractText(filePath As String, fileExt As String) As String
        Dim text As String = ""
        Try
            Select Case fileExt.ToLower()
                Case ".pdf"
                    Dim reader As New iTextSharp.text.pdf.PdfReader(filePath)
                    Dim sb As New System.Text.StringBuilder()
                    For i As Integer = 1 To reader.NumberOfPages
                        sb.Append(iTextSharp.text.pdf.parser.PdfTextExtractor.GetTextFromPage(reader, i))
                    Next
                    reader.Close()
                    text = sb.ToString()
                    If String.IsNullOrWhiteSpace(text) Then text = OcrPdf(filePath)
                Case ".jpg", ".jpeg", ".png", ".tiff", ".bmp"
                    text = OcrImage(filePath)
                Case ".xlsx", ".xls"
                    text = ExtractExcelText(filePath)
                Case ".docx"
                    text = ExtractWordText(filePath)
            End Select
        Catch
            text = ""
        End Try
        Return text
    End Function

    Private Function OcrImage(filePath As String) As String
        Dim tessDataPath As String = Server.MapPath("~/tessdata")
        Using engine As New Tesseract.TesseractEngine(tessDataPath, "eng")
            Using img = Tesseract.Pix.LoadFromFile(filePath)
                Using page = engine.Process(img)
                    Return page.GetText()
                End Using
            End Using
        End Using
    End Function

    Private Function OcrPdf(filePath As String) As String
        Return ""
    End Function

    Private Function ExtractExcelText(filePath As String) As String
        Dim sb As New System.Text.StringBuilder()
        Using stream As New FileStream(filePath, FileMode.Open, FileAccess.Read)
            Using reader = ExcelDataReader.ExcelReaderFactory.CreateReader(stream)
                Dim ds = reader.AsDataSet()
                For Each table As DataTable In ds.Tables
                    For Each row As DataRow In table.Rows
                        For Each col As Object In row.ItemArray
                            If col IsNot Nothing Then sb.Append(col.ToString() & " ")
                        Next
                    Next
                Next
            End Using
        End Using
        Return sb.ToString()
    End Function

    Private Function ExtractWordText(filePath As String) As String
        Dim sb As New System.Text.StringBuilder()
        Using doc = WordprocessingDocument.Open(filePath, False)
            For Each para In doc.MainDocumentPart.Document.Body.Elements(
                             Of DocumentFormat.OpenXml.Wordprocessing.Paragraph)()
                sb.AppendLine(para.InnerText)
            Next
        End Using
        Return sb.ToString()
    End Function

    ' ============================================================
    '  إرسال الإشعارات للأشخاص اللي Notify = true
    ' ============================================================
    Private Sub SendNotifications(docID As Integer, docName As String,
                                   editorName As String,
                                   accessListJson As String,
                                   liaisonJson As String)

        ' جمعي كل الأشخاص اللي Notify = true من الـ JSON
        Dim notifyPersons As New List(Of (PersonID As Integer, AccessLevel As String))

        ' من Manual Access List
        If Not String.IsNullOrEmpty(accessListJson) AndAlso accessListJson <> "[]" Then
            For Each item In Newtonsoft.Json.Linq.JArray.Parse(accessListJson)
                Dim notify As Boolean = False
                If item("Notify") IsNot Nothing Then
                    Boolean.TryParse(item("Notify").ToString(), notify)
                End If
                If notify Then
                    notifyPersons.Add((CInt(item("PersonID")), item("AccessLevel").ToString()))
                End If
            Next
        End If

        ' من Liaison List
        If Not String.IsNullOrEmpty(liaisonJson) AndAlso liaisonJson <> "[]" Then
            For Each item In Newtonsoft.Json.Linq.JArray.Parse(liaisonJson)
                Dim notify As Boolean = False
                If item("Notify") IsNot Nothing Then
                    Boolean.TryParse(item("Notify").ToString(), notify)
                End If
                If notify Then
                    notifyPersons.Add((CInt(item("PersonID")), item("AccessLevel").ToString()))
                End If
            Next
        End If

        If notifyPersons.Count = 0 Then Return

        ' لكل شخص → تحقق من التكرار ثم أرسل
        For Each person In notifyPersons

            ' تحقق: هل أُرسل له إشعار لهذا المستند من نفس المحرر اليوم؟
            Dim alreadySent As Integer = CInt(DB.ExecuteScalar("
            SELECT COUNT(*) FROM Notifications
            WHERE UserID     = @UserID
              AND DocumentID = @DocID
              AND CAST(CreatedAt AS DATE) = CAST(GETDATE() AS DATE)",
                New Dictionary(Of String, Object) From {
                    {"@UserID", person.PersonID},
                    {"@DocID", docID}
                }))


            ' بناء نص الإشعار
            Dim message As String = $"Document ""{docName}"" has been edited by {editorName}. Your access level: {person.AccessLevel}."

            ' حفظ في جدول Notifications
            ' بعد
            ' غيري الـ INSERT في SendNotifications
            ' حفظ في جدول Notifications
            DB.Execute("
    INSERT INTO Notifications (UserID, AssigneeID, Message, Type, IsRead, CreatedAt, DocumentID)
    VALUES (@UserID, @AssigneeID, @Message, 'DocumentEdit', 0, GETDATE(), @DocID)",
    New Dictionary(Of String, Object) From {
        {"@UserID", person.PersonID},
        {"@AssigneeID", DBNull.Value},
        {"@Message", message},
        {"@DocID", docID}
    })

            ' جيبي إيميل الشخص
            Dim emailResult = DB.ExecuteScalar("
            SELECT Email FROM Users WHERE UserID = @UserID",
                New Dictionary(Of String, Object) From {{"@UserID", person.PersonID}})

            If emailResult Is Nothing Then Continue For
            Dim toEmail As String = emailResult.ToString()

            ' إرسال إيميل Gmail
            Try
                Dim mail As New System.Net.Mail.MailMessage()
                mail.From = New System.Net.Mail.MailAddress("rayatwaissi12@gmail.com", "DocHub")
                mail.To.Add(toEmail)
                mail.Subject = $"[DocHub] Document Updated: {docName}"
                mail.IsBodyHtml = True
                mail.Body = $"
                <div style='font-family:sans-serif;padding:20px;'>
                    <h3 style='color:#1f6fb2;'>📄 Document Updated</h3>
                    <p><strong>Document:</strong> {docName}</p>
                    <p><strong>Edited by:</strong> {editorName}</p>
                    <p><strong>Your access level:</strong> {person.AccessLevel}</p>
                    <hr/>
                    <p style='color:#888;font-size:12px;'>DocHub System</p>
                </div>"

                Dim smtp As New System.Net.Mail.SmtpClient("smtp.gmail.com", 587)
                smtp.EnableSsl = True
                smtp.Credentials = New System.Net.NetworkCredential(
                    "rayatwaissi12@gmail.com", "clzz mzpt qhay ubvy")
                smtp.Send(mail)
            Catch
                ' لو فشل الإيميل، الإشعار الداخلي مسجل — ما نوقف العملية
            End Try

        Next

    End Sub

End Class