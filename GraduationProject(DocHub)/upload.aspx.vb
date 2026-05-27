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

            Dim selectedDepts As String = hfSelectedDepts.Value

            If Not String.IsNullOrEmpty(selectedDepts) Then

                LoadProgramsByDepartments(selectedDepts)
                LoadLiaisonsForDepts(selectedDepts)

            Else

                repPrograms.DataSource = Nothing
                repPrograms.DataBind()

                repLiaison.DataSource = Nothing
                repLiaison.DataBind()

            End If

            ScriptManager.RegisterStartupScript(Me, Me.GetType(),
            "restorePrograms", "restoreSelectedPrograms();", True)

        End If

        ' ======================================================
        ' 5. Access List من Session
        ' ======================================================
        If Session("AccessList") IsNot Nothing Then
            repAccessList.DataSource = Session("AccessList")
            repAccessList.DataBind()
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
                          r.RoleName AS PersonRole
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
                   WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                     AND u.UserID <> @UID
                   ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case ROLE_LIAISON
                sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,
                          r.RoleName AS PersonRole
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
                   WHERE (u.FullName LIKE @Search OR r.RoleName LIKE @Search)
                     AND u.UserID <> @UID
                     AND (u.RoleID = " & ROLE_LIAISON & "
                          OR (u.RoleID IN (" & ROLE_STAFF & "," & ROLE_DEPT_HEAD & ") AND u.DeptID = " & CurrentDeptID & "))
                   ORDER BY u.FullName"
                params.Add("@Search", term)
                params.Add("@UID", CurrentUserID)

            Case ROLE_DEPT_HEAD
                sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName,
                          r.RoleName AS PersonRole
                   FROM Users u
                   LEFT JOIN Roles r ON u.RoleID = r.RoleID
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

    ' ============================================================
    '  إضافة شخص للـ Access List (Session مؤقت)
    ' ============================================================

    ' ============================================================
    '  تحديث Liaisons عند تغيير الأقسام
    ' ============================================================
    Protected Sub Page_PreRender(sender As Object, e As EventArgs) Handles Me.PreRender

        Dim selectedDepts As String = hfSelectedDepts.Value

        If Not String.IsNullOrEmpty(selectedDepts) Then
            LoadLiaisonsForDepts(selectedDepts)
        End If

    End Sub




    Protected Sub hfSelectedDepts_ValueChanged(sender As Object, e As EventArgs)

        Dim selectedDepts As String = hfSelectedDepts.Value

        If Not String.IsNullOrEmpty(selectedDepts) Then
            LoadProgramsByDepartments(selectedDepts)
            upPrograms.Update()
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
    {"@EditedBy", uploadedBy},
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

                DB.Execute(sqlUpdate, paramsUpdate)

            End If

        Catch ex As Exception
            ShowError("Database error: " & ex.Message)
            Return
        End Try

        ' 4. احفظ الـ Access List
        Dim json As String = hfAccessListJSON.Value
        If Not String.IsNullOrEmpty(json) Then
            Dim items = Newtonsoft.Json.Linq.JArray.Parse(json)
            For Each item In items
                Dim sqlAccess As String = "
            INSERT INTO Document_Access (DocumentID, UserID, AccessLevel)
            VALUES (@DocID, @UserID, @AccessLevel)"
                Dim paramsAccess As New Dictionary(Of String, Object) From {
            {"@DocID", newDocID},
            {"@UserID", CInt(item("PersonID"))},
            {"@AccessLevel", item("AccessLevel").ToString()}
        }
                DB.Execute(sqlAccess, paramsAccess)
            Next
        End If

        ' احفظ الـ Liaisons من الأقسام
        For Each item As RepeaterItem In repLiaison.Items
            Dim ddl As DropDownList = CType(item.FindControl("ddlLiaisonAccess"), DropDownList)
            Dim hfID As HiddenField = CType(item.FindControl("hfLiaisonID"), HiddenField)
            If ddl IsNot Nothing AndAlso hfID IsNot Nothing Then
                Dim sqlAccess As String = "
            INSERT INTO Document_Access (DocumentID, UserID, AccessLevel)
            VALUES (@DocID, @UserID, @AccessLevel)"
                Dim paramsAccess As New Dictionary(Of String, Object) From {
            {"@DocID", newDocID},
            {"@UserID", CInt(hfID.Value)},
            {"@AccessLevel", ddl.SelectedValue}
        }
                DB.Execute(sqlAccess, paramsAccess)
            End If
        Next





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
        dt.Columns.Add("PersonID", GetType(Integer))    ' ← جديد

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
    ORDER BY p.ProgramName"

        Dim dt As DataTable = DB.GetData(sql)

        repPrograms.DataSource = dt
        repPrograms.DataBind()

    End Sub
    Private Function IsUpperManagement() As Boolean
        Return CurrentRoleID = ROLE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN_QUALITY OrElse
               CurrentRoleID = ROLE_QUALITY_OFFICE
    End Function

End Class
