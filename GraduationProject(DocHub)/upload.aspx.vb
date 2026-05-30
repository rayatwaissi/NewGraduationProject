Imports System.Data
Imports System.IO
Imports ExcelDataReader
Imports DocumentFormat.OpenXml.Packaging
Public Class upload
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



    ' ============================================================
    '  Page Load
    ' ============================================================
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        ' ======================================================
        ' 1. تسجيل الدخول
        ' ======================================================
        If Session("UserID") Is Nothing Then
            Response.Redirect("Login.aspx")
        End If
        CurrentUserID = CInt(Session("UserID"))
        CurrentRoleID = CInt(Session("RoleID"))
        CurrentDeptID = If(Session("DeptID") IsNot Nothing AndAlso Session("DeptID").ToString() <> "", CInt(Session("DeptID")), 0)
        Dim roleID As Integer = CInt(Session("RoleID"))
        Dim userID As Integer = CInt(Session("UserID"))
        ' في Page_Load بعد التحقق من الصلاحيات


        btnAddPerson.Visible = (CurrentRoleID <> ROLE_STAFF)
        pnlAccessSection.Visible = (CurrentRoleID <> ROLE_STAFF)
        ' أو بالـ CSS

        ' ======================================================
        ' 2. صلاحيات الرفع
        ' ======================================================
        If roleID = ROLE_STAFF Then
            Dim sql As String = "
    SELECT COUNT(*) 
    FROM Task_Assignees
    WHERE UserID = @UserID
    AND CanUpload = 1
    AND Status = 'Pending'"

            Dim params As New Dictionary(Of String, Object) From {
        {"@UserID", userID}
    }

            Dim count As Integer = CInt(DB.ExecuteScalar(sql, params))

            If count = 0 Then
                Response.Redirect("Dashboard.aspx")
            End If
        End If

        ' ======================================================
        ' 3. أول تحميل فقط
        ' ======================================================
        If Not IsPostBack Then
            LoadCategories()
            LoadAcademicYears()
            LoadDepartments()
            LoadPersonList("")
        End If

        ' ======================================================
        ' 4. بعد أي PostBack (الأهم)
        ' ======================================================

        If IsPostBack Then
            If ScriptManager1.IsInAsyncPostBack AndAlso
       ScriptManager1.AsyncPostBackSourceElementID = upLiaison.ClientID Then
                ' upLiaison_Load بيتكفل
            Else
                ' full postback — أعيدي بناء repLiaison من JSON بس
                Dim liaisonJson As String = hfLiaisonAccessJSON.Value
                If Not String.IsNullOrEmpty(liaisonJson) AndAlso liaisonJson <> "[]" Then
                    Try
                        Dim liaisonItems = Newtonsoft.Json.Linq.JArray.Parse(liaisonJson)
                        Dim removedIDs = If(hfRemovedPersons.Value, "").Split(","c) _
                    .Where(Function(x) x.Trim() <> "") _
                    .Select(Function(x) x.Trim()) _
                    .ToList()
                        Dim dt As New DataTable()
                        dt.Columns.Add("UserID")
                        dt.Columns.Add("LiaisonName")
                        dt.Columns.Add("LiaisonRole")
                        dt.Columns.Add("DeptCode")
                        For Each item In liaisonItems
                            Dim pid As String = item("PersonID").ToString().Trim()
                            If Not removedIDs.Contains(pid) Then
                                Dim row = dt.NewRow()
                                row("UserID") = pid
                                row("LiaisonName") = If(item("PersonName") IsNot Nothing, item("PersonName").ToString(), "")
                                row("LiaisonRole") = If(item("PersonRole") IsNot Nothing, item("PersonRole").ToString(), "")
                                row("DeptCode") = ""
                                dt.Rows.Add(row)
                            End If
                        Next
                        repLiaison.DataSource = dt
                        repLiaison.DataBind()
                        upLiaison.Update()
                    Catch ex As Exception
                        repLiaison.DataSource = Nothing
                        repLiaison.DataBind()
                        upLiaison.Update()
                    End Try
                Else
                    repLiaison.DataSource = Nothing
                    repLiaison.DataBind()
                    upLiaison.Update()
                End If
            End If
            ScriptManager.RegisterStartupScript(Me, Me.GetType(),
        "restorePrograms", "setTimeout(pageLoad, 50);", True)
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
        Dim sql As String

        If IsUpperManagement() Then
            sql = "SELECT DeptID, DeptName FROM Departments ORDER BY DeptName"
        ElseIf CurrentRoleID = ROLE_LIAISON Then
            sql = "SELECT DeptID, DeptName FROM Departments ORDER BY DeptName"
        Else
            sql = "SELECT DeptID, DeptName FROM Departments WHERE DeptID = @DeptID"
        End If

        Dim params As New Dictionary(Of String, Object)
        If Not IsUpperManagement() AndAlso CurrentRoleID <> ROLE_LIAISON Then
            params.Add("@DeptID", CurrentDeptID)
        End If

        Dim dt As DataTable = DB.GetData(sql, params)
        repDepts.DataSource = dt
        repDepts.DataBind()
    End Sub

    Private Sub LoadPersonList(search As String)
        Dim sql As String = ""
        Dim params As New Dictionary(Of String, Object)
        Dim term As String = "%" & search & "%"

        Select Case CurrentRoleID

            Case ROLE_DEAN, ROLE_VICE_DEAN, ROLE_VICE_DEAN_QUALITY, ROLE_QUALITY_OFFICE
                sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,

                          r.RoleName AS PersonRole, d.DeptName
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
                    LEFT JOIN Departments d ON u.DeptID = d.DeptID

                   WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                     AND u.UserID <> @UID
                   ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case ROLE_LIAISON
                sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,

                          r.RoleName AS PersonRole, d.DeptName
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
                    LEFT JOIN Departments d ON u.DeptID = d.DeptID

                   WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                     AND u.UserID <> @UID
                     AND (u.RoleID = " & ROLE_LIAISON & "
                          OR (u.RoleID IN (" & ROLE_STAFF & "," & ROLE_DEPT_HEAD & ") AND u.DeptID = " & CurrentDeptID & "))
                   ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case ROLE_DEPT_HEAD
                sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,

                          r.RoleName AS PersonRole, d.DeptName
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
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

    ' ============================================================
    '  البحث داخل الـ Popup
    ' ============================================================
    Protected Sub txtPersonSearch_TextChanged(sender As Object, e As EventArgs)
        Dim search As String = txtPersonSearch.Text
        LoadPersonList(search)
        upPersonSearch.Update()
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



    Private Sub LoadLiaisonsForDepts(deptIds As String)
        Dim ids() As String = deptIds.Split(",")
        Dim safeIds As New List(Of String)
        For Each id As String In ids
            Dim trimmed As String = id.Trim()
            If IsNumeric(trimmed) Then safeIds.Add(trimmed)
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
            LEFT JOIN Roles r ON u.RoleID = r.RoleID
            WHERE d.DeptID IN (" & safeDeptIds & ")
            ORDER BY d.DeptName, u.FullName"

            Case ROLE_LIAISON
                sql = "
            SELECT u.UserID,
                   u.FullName AS LiaisonName,
                   r.RoleName AS LiaisonRole,
                   d.DeptName AS DeptCode
            FROM Users u
            INNER JOIN Departments d ON u.DeptID = d.DeptID
            LEFT JOIN Roles r ON u.RoleID = r.RoleID
            WHERE u.UserID <> " & CurrentUserID & "
              AND (
                  (u.RoleID = " & ROLE_LIAISON & " AND u.DeptID IN (" & safeDeptIds & "))
               OR (u.RoleID IN (" & ROLE_STAFF & "," & ROLE_DEPT_HEAD & ") AND u.DeptID = " & CurrentDeptID & " AND " & CurrentDeptID & " IN (" & safeDeptIds & "))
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
            LEFT JOIN Roles r ON u.RoleID = r.RoleID
            WHERE u.RoleID = " & ROLE_STAFF & "
              AND u.DeptID = " & CurrentDeptID & "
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
        If Not fuDocument.HasFile OrElse
   txtDocName.Text.Trim() = "" OrElse
   ddlCategory.SelectedValue = "0" Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
        "Swal.fire({icon:'warning',title:'Missing Fields',text:'Please fill in all required fields.',confirmButtonText:'OK'});", True)
            Return
        End If

        ' تحقق من نوع الملف
        Dim allowedExtensions() As String = {".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".tiff", ".bmp"}
        Dim fileExt As String = Path.GetExtension(fuDocument.FileName).ToLower()

        If Not allowedExtensions.Contains(fileExt) Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
        "Swal.fire({icon:'warning',title:'Invalid File',text:'Only PDF, Word, and Excel files are allowed.',confirmButtonText:'OK'});", True)
            Return
        End If
        ' 2. القسم
        If hfSelectedDepts.Value.Trim() = "" Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
            "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one department.',confirmButtonText:'OK'});", True)
            Return
        End If

        ' 3. البرنامج
        If hfSelectedPrograms.Value.Trim() = "" Then
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
            "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one program.',confirmButtonText:'OK'});", True)
            Return
        End If

        ' 2. احفظ الملف
        Dim uploadsFolder As String = Server.MapPath("~/Uploads/")
        If Not Directory.Exists(uploadsFolder) Then Directory.CreateDirectory(uploadsFolder)


        Dim uniqueName As String = Guid.NewGuid().ToString() & fileExt
        Dim fullPath As String = Path.Combine(uploadsFolder, uniqueName)
        Dim relativePath As String = "~/Uploads/" & uniqueName

        Try
            fuDocument.SaveAs(fullPath)
        Catch ex As Exception
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
        "Swal.fire({icon:'error',title:'Error',text:'File save failed.',confirmButtonText:'OK'});", True)
            Return
        End Try

        ' 3. احفظ في Documents باستخدام ExecuteWithID
        Dim uploadedBy As Integer = CInt(Session("UserID"))
        Dim categoryID As Integer = CInt(ddlCategory.SelectedValue)
        Dim academicYear As String = ddlAcademicYear.SelectedValue

        ' استخراج النص
        Dim extractedText As String = ExtractText(fullPath, fileExt)

        Dim sqlDoc As String = "
INSERT INTO Documents
    (DocumentName, FileType, FilePath, CategoryID,
     AcademicYear, Description, ExtractedText,
     UploadedBy, IsPublic, IsDeleted, CurrentVersion)
VALUES
    (@DocName, @FileType, @FilePath, @CategoryID,
     @AcademicYear, @Description, @ExtractedText,
     @UploadedBy, 0, 0, 1)"
        Dim paramsDoc As New Dictionary(Of String, Object) From {
    {"@DocName", txtDocName.Text.Trim()},
    {"@FileType", fileExt.TrimStart(".")},
    {"@FilePath", relativePath},
    {"@CategoryID", categoryID},
    {"@AcademicYear", academicYear},
    {"@Description", txtDescription.Text.Trim()},
    {"@ExtractedText", extractedText},
    {"@UploadedBy", uploadedBy}
}
        Dim newDocID As Integer = 0






        Try
            newDocID = DB.ExecuteWithID(sqlDoc, paramsDoc)


            ' حفظ في Document_Versions
            Dim sqlVersion As String = "
INSERT INTO Document_Versions
    (DocumentID, VersionNumber, FilePath, EditedBy, EditComment, CreatedAt)
VALUES
    (@DocumentID, 1, @FilePath, @EditedBy, @EditComment, GETDATE())"


            Dim paramsVersion As New Dictionary(Of String, Object) From {
    {"@DocumentID", newDocID},
    {"@FilePath", relativePath},
   {"@EditedBy", DBNull.Value},
    {"@EditComment", "Initial upload"}
}
            DB.Execute(sqlVersion, paramsVersion)

            Dim selectedPrograms As String = hfSelectedPrograms.Value

            If Not String.IsNullOrEmpty(selectedPrograms) Then

                Dim programs() As String = selectedPrograms.Split(",")

                For Each programID As String In programs

                    If IsNumeric(programID) Then

                        Dim sqlProgram As String = "
                    INSERT INTO Document_Programs
                        (DocumentID, ProgramID)
                    VALUES
                        (@DocumentID, @ProgramID)"

                        Dim paramsProgram As New Dictionary(Of String, Object) From {
                    {"@DocumentID", newDocID},
                    {"@ProgramID", CInt(programID)}
                }

                        DB.Execute(sqlProgram, paramsProgram)

                    End If

                Next

            End If


            Dim assigneeID As String = Request.QueryString("AssigneeID")

            If Not String.IsNullOrEmpty(assigneeID) Then

                Dim sqlUpdate As String = "
            UPDATE Task_Assignees
            SET
                UploadedDocID = @DocID,
                Status = 'Done',
                CompletedAt = GETDATE()
            WHERE AssigneeID = @AssigneeID"

                Dim paramsUpdate As New Dictionary(Of String, Object) From {
            {"@DocID", newDocID},
            {"@AssigneeID", assigneeID}
        }

                DB.Execute(sqlUpdate, paramsUpdate)   ' ← صح
            End If


        Catch ex As Exception
            ScriptManager.RegisterStartupScript(Me, Me.GetType(), "err",
        "Swal.fire({icon:'error',title:'Error',text:'Database error occurred.',confirmButtonText:'OK'});", True)
            Return
        End Try

        ' 4. احفظ الـ Access List
        Dim json As String = hfAccessListJSON.Value
        If Not String.IsNullOrEmpty(json) Then
            Dim items = Newtonsoft.Json.Linq.JArray.Parse(json)
            For Each item In items
                Dim accessLevel As String = item("AccessLevel").ToString()
                Dim sqlAccess As String = "
            INSERT INTO Document_Access (DocumentID, UserID, AccessLevel)
            VALUES (@DocID, @UserID, @AccessLevel)"
                Dim paramsAccess As New Dictionary(Of String, Object) From {
            {"@DocID", newDocID},
            {"@UserID", CInt(item("PersonID"))},
            {"@AccessLevel", accessLevel}
        }
                DB.Execute(sqlAccess, paramsAccess)
            Next
        End If

        Dim removedIDs = If(hfRemovedPersons.Value, "").Split(","c) _
    .Where(Function(x) x.Trim() <> "") _
    .Select(Function(x) x.Trim()) _
    .ToList()

        Dim liaisonJson As String = hfLiaisonAccessJSON.Value
        If Not String.IsNullOrEmpty(liaisonJson) Then
            Dim liaisonItems = Newtonsoft.Json.Linq.JArray.Parse(liaisonJson)
            For Each item In liaisonItems
                Dim pid As String = item("PersonID").ToString().Trim()
                If removedIDs.Contains(pid) Then Continue For
                Dim sqlAccess As String = "
            INSERT INTO Document_Access (DocumentID, UserID, AccessLevel)
            VALUES (@DocID, @UserID, @AccessLevel)"
                Dim paramsAccess As New Dictionary(Of String, Object) From {
            {"@DocID", newDocID},
            {"@UserID", CInt(pid)},
            {"@AccessLevel", item("AccessLevel").ToString()}
        }
                DB.Execute(sqlAccess, paramsAccess)
            Next
        End If

        SendUploadNotifications(newDocID, txtDocName.Text.Trim())


        ScriptManager.RegisterStartupScript(Me, Me.GetType(), "saved",
    "Swal.fire({
        icon:'success',
        title:'Upload Successful!',
        text:'The file has been uploaded successfully.',
        confirmButtonText:'OK',
        confirmButtonColor:'#1f6fb2'
    }).then(function(result){
        if(result.isConfirmed){
            window.location.href='Dashboard.aspx';
        }
    });", True)


        ' 5. نظّف وحوّل
        Session.Remove("AccessList")

    End Sub

    ' ============================================================
    '  Helpers
    ' ============================================================






    Private Function ExtractText(filePath As String, fileExt As String) As String
        Dim text As String = ""

        Try
            Select Case fileExt.ToLower()

            ' PDF
                Case ".pdf"
                    Dim reader As New iTextSharp.text.pdf.PdfReader(filePath)
                    Dim sb As New System.Text.StringBuilder()
                    For i As Integer = 1 To reader.NumberOfPages
                        sb.Append(iTextSharp.text.pdf.parser.PdfTextExtractor.GetTextFromPage(reader, i))
                    Next
                    reader.Close()
                    text = sb.ToString()

                    ' لو الـ PDF صورة والنص فاضي، جرب OCR
                    If String.IsNullOrWhiteSpace(text) Then
                        text = OcrPdf(filePath)
                    End If

            ' صور
                Case ".jpg", ".jpeg", ".png", ".tiff", ".bmp"
                    text = OcrImage(filePath)

            ' Excel
                Case ".xlsx", ".xls"
                    text = ExtractExcelText(filePath)

                Case ".docx"
                    text = ExtractWordText(filePath)
            End Select

        Catch ex As Exception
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
        ' تحويل PDF لصورة وعمل OCR - محتاج ghostscript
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
                            If col IsNot Nothing Then
                                sb.Append(col.ToString() & " ")
                            End If
                        Next
                    Next
                Next
            End Using
        End Using
        Return sb.ToString()
    End Function

    Private Function ExtractWordText(filePath As String) As String
        Dim sb As New System.Text.StringBuilder()

        Using doc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(filePath, False)
            Dim body = doc.MainDocumentPart.Document.Body
            For Each para In body.Elements(Of DocumentFormat.OpenXml.Wordprocessing.Paragraph)()
                sb.AppendLine(para.InnerText)
            Next
        End Using

        Return sb.ToString()
    End Function
    Private Sub LoadProgramsByDepartments(deptIds As String)

        Dim ids() As String = deptIds.Split(",")


        Dim safeIds As New List(Of String)

        For Each id As String In ids

            Dim trimmed As String = id.Trim()

            If IsNumeric(trimmed) Then
                safeIds.Add(trimmed)
            End If

        Next

        If safeIds.Count = 0 Then

            repPrograms.DataSource = Nothing
            repPrograms.DataBind()
            Return

        End If

        Dim safeDeptIds As String = String.Join(",", safeIds)

        Dim sql As String = "
    SELECT
        p.ProgramID,
        p.ProgramName,
        d.DeptName
    FROM Programs p
    INNER JOIN Departments d
        ON p.DeptID = d.DeptID
    WHERE p.DeptID IN (" & safeDeptIds & ")

   ORDER BY d.DeptName, p.ProgramName"

        Dim dt As DataTable = DB.GetData(sql)

        repPrograms.DataSource = dt
        repPrograms.DataBind()

    End Sub


    Protected Sub upLiaison_Load(sender As Object, e As EventArgs) Handles upLiaison.Load
        If Not ScriptManager1.IsInAsyncPostBack Then Return
        If ScriptManager1.AsyncPostBackSourceElementID <> upLiaison.ClientID Then Return

        Dim depts As String = Page.Request.Form("__EVENTARGUMENT")

        hfSelectedDepts.Value = depts

        If String.IsNullOrWhiteSpace(depts) Then
            repPrograms.DataSource = Nothing
            repPrograms.DataBind()
            repLiaison.DataSource = Nothing
            repLiaison.DataBind()
            upLiaison.Update()
            Return
        End If

        LoadProgramsByDepartments(depts)
        LoadLiaisonsForDepts(depts)
        ScriptManager.RegisterStartupScript(Me, Me.GetType(),
        "restore", "setTimeout(pageLoad, 50);", True)
    End Sub

    Private Function IsUpperManagement() As Boolean
        Return CurrentRoleID = ROLE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN_QUALITY OrElse
               CurrentRoleID = ROLE_QUALITY_OFFICE
    End Function

    Private Sub SendUploadNotifications(docID As Integer, docName As String)
        Try
            Dim json As String = hfAccessListJSON.Value
            If String.IsNullOrEmpty(json) Then Return

            Dim items = Newtonsoft.Json.Linq.JArray.Parse(json)

            For Each item In items
                ' تحققي من Notify
                Dim notify As Boolean = False
                If item("Notify") IsNot Nothing Then
                    Boolean.TryParse(item("Notify").ToString(), notify)
                End If
                If Not notify Then Continue For

                Dim personID As Integer = CInt(item("PersonID"))
                Dim accessLevel As String = item("AccessLevel").ToString()

                ' حدّدي نوع الصلاحية
                Dim accessMsg As String = ""
                Select Case accessLevel
                    Case "View Only" : accessMsg = "view"
                    Case "View + Download" : accessMsg = "view and download"
                    Case "Edit" : accessMsg = "edit"
                    Case "Full Access" : accessMsg = "fully access"
                End Select

                Dim msg As String = $"A new document ""{docName}"" has been uploaded. You have permission to {accessMsg} it."

                ' حفظ الإشعار في DB
                Dim sqlN As String = "
                INSERT INTO Notifications (UserID, AssigneeID, Message, Type, IsRead, CreatedAt)
                VALUES (@uid, @aid, @msg, 'Upload', 0, GETDATE())"
                Dim paramsN As New Dictionary(Of String, Object) From {
                    {"@uid", CurrentUserID},
                    {"@aid", personID},
                    {"@msg", msg}
                }
                DB.Execute(sqlN, paramsN)

                ' إرسال إيميل
                SendUploadEmail(personID, docName, accessMsg)
            Next

            ' نفس الشي للـ Liaison List
            Dim liaisonJson As String = hfLiaisonAccessJSON.Value
            If String.IsNullOrEmpty(liaisonJson) Then Return

            Dim liaisonItems = Newtonsoft.Json.Linq.JArray.Parse(liaisonJson)
            Dim removedIDs = If(hfRemovedPersons.Value, "").Split(","c) _
                .Where(Function(x) x.Trim() <> "") _
                .Select(Function(x) x.Trim()).ToList()

            For Each item In liaisonItems
                Dim pid As String = item("PersonID").ToString().Trim()
                If removedIDs.Contains(pid) Then Continue For

                Dim notify As Boolean = False
                If item("Notify") IsNot Nothing Then
                    Boolean.TryParse(item("Notify").ToString(), notify)
                End If
                If Not notify Then Continue For

                Dim personID As Integer = CInt(pid)
                Dim accessLevel As String = item("AccessLevel").ToString()

                Dim accessMsg As String = ""
                Select Case accessLevel
                    Case "View Only" : accessMsg = "view"
                    Case "View + Download" : accessMsg = "view and download"
                    Case "Edit" : accessMsg = "edit"
                    Case "Full Access" : accessMsg = "fully access"
                End Select

                Dim msg As String = $"A new document ""{docName}"" has been uploaded. You have permission to {accessMsg} it."

                Dim sqlN As String = "
                INSERT INTO Notifications (UserID, AssigneeID, Message, Type, IsRead, CreatedAt)
                VALUES (@uid, @aid, @msg, 'Upload', 0, GETDATE())"
                Dim paramsN As New Dictionary(Of String, Object) From {
                    {"@uid", CurrentUserID},
                    {"@aid", personID},
                    {"@msg", msg}
                }
                DB.Execute(sqlN, paramsN)

                SendUploadEmail(personID, docName, accessMsg)
            Next

        Catch ex As Exception
            System.Diagnostics.Debug.WriteLine("Upload Notification Error: " & ex.Message)
        End Try
    End Sub

    Private Sub SendUploadEmail(personID As Integer, docName As String, accessLevel As String)
        Try
            Dim email As String = ""
            Dim fullName As String = ""

            Dim sqlU As String = "SELECT Email, FullName FROM Users WHERE UserID = @uid"
            Dim paramsU As New Dictionary(Of String, Object) From {{"@uid", personID}}
            Dim dt As DataTable = DB.GetData(sqlU, paramsU)

            If dt.Rows.Count = 0 Then Return
            email = dt.Rows(0)("Email").ToString()
            fullName = dt.Rows(0)("FullName").ToString()
            If email = "" Then Return

            Dim mail As New System.Net.Mail.MailMessage()
            mail.From = New System.Net.Mail.MailAddress("rayatwaissi12@gmail.com", "DocHub")
            mail.To.Add(email)
            mail.Subject = $"New Document Available: {docName}"
            mail.IsBodyHtml = True
            mail.Body = $"
            <div style='font-family:sans-serif;padding:20px;'>
                <h3 style='color:#0a2241;'>Hello {fullName},</h3>
                <p>A new document has been uploaded that you have access to:</p>
                <table style='border-collapse:collapse;width:100%;'>
                    <tr><td style='padding:8px;font-weight:bold;'>Document:</td>
                        <td style='padding:8px;'>{docName}</td></tr>
                    <tr style='background:#f5f5f5;'><td style='padding:8px;font-weight:bold;'>Your Permission:</td>
                        <td style='padding:8px;'>{accessLevel}</td></tr>
                </table>
                <p style='color:#888;margin-top:20px;'>DocHub System</p>
            </div>"

            Dim smtp As New System.Net.Mail.SmtpClient("smtp.gmail.com", 587)
            smtp.EnableSsl = True
            smtp.Credentials = New System.Net.NetworkCredential("rayatwaissi12@gmail.com", "clzz mzpt qhay ubvy")
            smtp.Send(mail)

        Catch ex As Exception
            System.Diagnostics.Debug.WriteLine("Upload Email Error: " & ex.Message)
        End Try
    End Sub



End Class
