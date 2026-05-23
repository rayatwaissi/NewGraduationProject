Imports System.Data
Imports System.Data.SqlClient
Imports System.Configuration
Imports System.IO
Imports ExcelDataReader

Public Class EditPage
    Inherits System.Web.UI.Page

    Private ReadOnly ConnStr As String =
        ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString

    Private ReadOnly Property CurrentUserID As Integer
        Get
            Return If(Session("UserID") IsNot Nothing, CInt(Session("UserID")), 0)
        End Get
    End Property

    Private ReadOnly Property CurrentRoleID As Integer
        Get
            Return If(Session("RoleID") IsNot Nothing, CInt(Session("RoleID")), -1)
        End Get
    End Property

    Private ReadOnly Property CurrentDeptID As Integer
        Get
            Return If(Session("DeptID") IsNot Nothing, CInt(Session("DeptID")), 0)
        End Get
    End Property

    ' ── من وين جاء الـ Edit (task أو docview) ──
    Private ReadOnly Property AssigneeID As Integer
        Get
            Return If(Request.QueryString("assigneeID") <> "", CInt(Request.QueryString("assigneeID")), 0)
        End Get
    End Property

    Private ReadOnly Property DocID As Integer
        Get
            Return If(Request.QueryString("docID") <> "", CInt(Request.QueryString("docID")), 0)
        End Get
    End Property

    ' ─────────────────────────────────────────
    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        If CurrentUserID = 0 Then
            Response.Redirect("Login.aspx")
            Return
        End If

        If Not IsPostBack Then
            Dim targetDocID As Integer = GetTargetDocID()
            If targetDocID = 0 Then
                Response.Redirect("Dashboard.aspx")
                Return
            End If

            LoadDocumentInfo(targetDocID)
            LoadDepartments()
            LoadPrograms()
            LoadCategories()


            LoadAcademicYears()
            LoadDeptCheckbox()
            ' إخفاء الـ Access Control للموظف العادي
            PanelDeptUsers.Visible = (CurrentRoleID < 7)
        Else
            ' نحفظ الصلاحيات قبل أي DataBind
            SaveCurrentPermissions()
            If Session("EditAccess") IsNot Nothing Then
                rptDeptAccess.DataSource = CType(Session("EditAccess"), DataTable)
                rptDeptAccess.DataBind()
                RestorePermissions()
            End If
        End If
    End Sub

    ' ── نحدد الـ DocumentID المراد تعديله ──
    Private Function GetTargetDocID() As Integer
        If DocID > 0 Then Return DocID

        If AssigneeID > 0 Then
            Dim sql As String = "SELECT TargetDocumentID FROM Task_Assignees WHERE AssigneeID = @ID AND UserID = @UserID"
            Dim params As New Dictionary(Of String, Object) From {
                {"@ID", AssigneeID}, {"@UserID", CurrentUserID}
            }
            Dim dt As DataTable = DB.GetData(sql, params)
            If dt.Rows.Count > 0 AndAlso Not IsDBNull(dt.Rows(0)(0)) Then
                Return CInt(dt.Rows(0)(0))
            End If
        End If

        Return 0
    End Function

    ' ── تحميل معلومات الدوكيمنت ──
    Private Sub LoadDocumentInfo(docID As Integer)
        Dim sql As String = "
            SELECT d.*, 
                   u.FullName AS LastEditedBy,
                   dv.CreatedAt AS LastEditedAt,
                   d.CurrentVersion
            FROM Documents d
            LEFT JOIN Document_Versions dv ON dv.DocumentID = d.DocumentID 
                AND dv.VersionNumber = d.CurrentVersion
            LEFT JOIN Users u ON dv.EditedBy = u.UserID
            WHERE d.DocumentID = @DocID AND d.IsDeleted = 0"

        Dim params As New Dictionary(Of String, Object) From {{"@DocID", docID}}
        Dim dt As DataTable = DB.GetData(sql, params)

        If dt.Rows.Count = 0 Then
            Response.Redirect("Dashboard.aspx")
            Return
        End If

        Dim row As DataRow = dt.Rows(0)

        ' حفظ الـ DocID بالـ Session
        Session("EditDocID") = docID

        ' تعبئة الحقول
        txtName.Text = row("DocumentName").ToString()
        txtdesc.Text = If(IsDBNull(row("Description")), "", row("Description").ToString())

        ' الـ Info Bar
        lblCurrentlyEditing.Text = "<h5>" & row("DocumentName").ToString() & "</h5>"

        Dim lastBy As String = If(IsDBNull(row("LastEditedBy")), "—", row("LastEditedBy").ToString())
        Dim lastAt As String = If(IsDBNull(row("LastEditedAt")), "—",
                                   Convert.ToDateTime(row("LastEditedAt")).ToString("MMM dd, yyyy"))
        lblLastEdited.Text = "<h5>" & lastAt & " By " & lastBy & "</h5>"
        lblVersion.Text = "<h5>V" & row("CurrentVersion").ToString() & "</h5>"

        ' نحفظ الـ DeptID والـ ProgramID والـ CategoryID عشان نستخدمهم بعد LoadDepartments
        'Session("EditDeptID") = If(IsDBNull(row("DeptID")), 0, CInt(row("DeptID")))
        Session("EditProgramID") = If(IsDBNull(row("ProgramID")), 0, CInt(row("ProgramID")))
        Session("EditCategoryID") = If(IsDBNull(row("CategoryID")), 0, CInt(row("CategoryID")))
        Session("EditAcYear") = If(IsDBNull(row("AcademicYear")), "", row("AcademicYear").ToString())
        Session("EditDeptID") = If(IsDBNull(row("DeptID")), 0, CInt(row("DeptID")))
        ' لو 0 يعني كل الاقسام، نختار "All Departments"
        If CInt(Session("EditDeptID")) = 0 AndAlso CurrentRoleID <= 4 Then
            ' رح يتحدد تلقائياً لأن القيمة "0"
        End If
    End Sub

    ' ── تحميل الأقسام حسب الصلاحية ──
    Private Sub LoadDepartments()
        Dim sql As String
        Dim params As New Dictionary(Of String, Object)

        If CurrentRoleID <= 4 Then
            sql = "SELECT DeptID, DeptName FROM Departments ORDER BY DeptName"
        Else
            sql = "SELECT DeptID, DeptName FROM Departments WHERE DeptID = @DeptID"
            params.Add("@DeptID", CurrentDeptID)
        End If

        Dim dt As DataTable = DB.GetData(sql, params)
        ddlDept.Items.Clear()
        ddlDept.DataSource = dt
        ddlDept.DataTextField = "DeptName"
        ddlDept.DataValueField = "DeptID"
        ddlDept.DataBind()

        ' أضف "All Departments" بس للـ Dean/ViceDean/QualityOffice
        If CurrentRoleID <= 4 Then
            ddlDept.Items.Insert(0, New ListItem("All Departments", "0"))
        Else
            ddlDept.Items.Insert(0, New ListItem("Select Department", ""))
        End If

        Dim savedDept As Integer = CInt(Session("EditDeptID"))
        If savedDept > 0 Then
            Dim item = ddlDept.Items.FindByValue(savedDept.ToString())
            If item IsNot Nothing Then item.Selected = True
        End If
    End Sub

    ' ── تحميل البرامج حسب الصلاحية ──
    Private Sub LoadPrograms()
        Dim sql As String
        Dim params As New Dictionary(Of String, Object)

        If CurrentRoleID <= 4 Then
            sql = "SELECT ProgramID, ProgramName FROM Programs ORDER BY ProgramName"
        Else
            ' ضابط ارتباط، رئيس قسم، موظف - بس برامج قسمه
            sql = "SELECT ProgramID, ProgramName FROM Programs WHERE DeptID = @DeptID ORDER BY ProgramName"
            params.Add("@DeptID", CurrentDeptID)
        End If

        Dim dt As DataTable = DB.GetData(sql, params)
        ProgramList.Items.Clear()
        ProgramList.DataSource = dt
        ProgramList.DataTextField = "ProgramName"
        ProgramList.DataValueField = "ProgramID"
        ProgramList.DataBind()

        ' العميد ونائبه فقط عندهم خيار "اختياري"
        If CurrentRoleID <= 4 Then
            ProgramList.Items.Insert(0, New ListItem("-- Optional --", ""))
        End If

        ' نختار المحفوظ
        Dim savedProg As String = If(Session("EditProgramID") IsNot Nothing,
                                  Session("EditProgramID").ToString(), "")
        If savedProg <> "" AndAlso savedProg <> "0" Then
            Dim found = ProgramList.Items.FindByValue(savedProg)
            If found IsNot Nothing Then found.Selected = True
        End If
    End Sub

    ' ── تحميل الكاتيجوريز ──
    Private Sub LoadCategories()
        Dim sql As String = "SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryID"
        Dim dt As DataTable = DB.GetData(sql)
        CategoryList.Items.Clear()
        CategoryList.DataSource = dt
        CategoryList.DataTextField = "CategoryName"
        CategoryList.DataValueField = "CategoryID"
        CategoryList.DataBind()
        CategoryList.Items.Insert(0, New ListItem("Select Category", ""))

        Dim savedCat As Integer = CInt(Session("EditCategoryID"))
        If savedCat > 0 Then
            Dim item = CategoryList.Items.FindByValue(savedCat.ToString())
            If item IsNot Nothing Then item.Selected = True
        End If
    End Sub

    ' ── تحميل الأقسام بالـ Checkbox ──
    Private Sub LoadDeptCheckbox()
        Dim sql As String
        Dim params As New Dictionary(Of String, Object)

        If CurrentRoleID <= 4 Then
            sql = "SELECT DeptID, DeptName FROM Departments ORDER BY DeptName"
        Else
            sql = "SELECT DeptID, DeptName FROM Departments WHERE DeptID = @DeptID"
            params.Add("@DeptID", CurrentDeptID)
        End If

        Dim dt As DataTable = DB.GetData(sql, params)
        cblDeptAccess.DataSource = dt
        cblDeptAccess.DataTextField = "DeptName"
        cblDeptAccess.DataValueField = "DeptID"
        cblDeptAccess.DataBind()
    End Sub

    ' ── تحميل المستخدمين حسب الأقسام المختارة ──
    Private Sub LoadDeptUsers()
        Dim selectedDepts = GetSelectedDepts()

        If selectedDepts.Count = 0 Then
            chblDeptUsers.DataSource = Nothing
            chblDeptUsers.DataBind()
            Return
        End If

        Dim paramNames As New List(Of String)
        Dim params As New Dictionary(Of String, Object)
        For i As Integer = 0 To selectedDepts.Count - 1
            paramNames.Add("@d" & i)
            params.Add("@d" & i, selectedDepts(i))
        Next

        Dim sql As String = "
    SELECT U.UserID, 
           CONCAT(U.FullName, ' - ', R.RoleName, ' (', D.DeptName, ')') AS Display
    FROM Users U
    INNER JOIN Departments D ON U.DeptID = D.DeptID
    INNER JOIN Roles R ON U.RoleID = R.RoleID
    WHERE U.DeptID IN (" & String.Join(",", paramNames) & ")
    ORDER BY U.FullName"

        Dim dt As DataTable = DB.GetData(sql, params)
        chblDeptUsers.DataSource = dt
        chblDeptUsers.DataTextField = "Display"
        chblDeptUsers.DataValueField = "UserID"
        chblDeptUsers.DataBind()
    End Sub

    Private Function GetSelectedDepts() As List(Of String)
        Dim list As New List(Of String)
        For Each item As ListItem In cblDeptAccess.Items
            If item.Selected Then list.Add(item.Value)
        Next
        Return list
    End Function

    ' ─────────────────────────────────────────

    Protected Sub cblDeptAccess_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cblDeptAccess.SelectedIndexChanged
        ' لما يختار قسم يظهر اليوزرز تلقائياً
        Dim selectedDepts = GetSelectedDepts()
        If selectedDepts.Count > 0 Then
            pnlDeptUsers.Visible = True
            LoadDeptUsers()
            RestoreSelectedUsers()
        Else
            ' لو ما في قسم مختار نخفي القائمة
            chblDeptUsers.DataSource = Nothing
            chblDeptUsers.DataBind()
        End If
    End Sub


    Protected Sub btnAddDeptUsersConfirm_Click(sender As Object, e As EventArgs) Handles btnAddDeptUsersConfirm.Click
        Dim dt As DataTable

        If Session("EditAccess") IsNot Nothing Then
            dt = CType(Session("EditAccess"), DataTable)
        Else
            dt = New DataTable
            dt.Columns.Add("ID")
            dt.Columns.Add("Name")
            dt.Columns.Add("Role")
            dt.Columns.Add("Department")
            dt.Columns.Add("Permission", GetType(String))
        End If

        For Each item As ListItem In chblDeptUsers.Items
            If item.Selected Then
                If dt.Select("ID='" & item.Value & "'").Length = 0 AndAlso
   item.Value <> CurrentUserID.ToString() Then
                    Dim sql As String = "
                        SELECT U.UserID, U.FullName, R.RoleName, D.DeptName
                        FROM Users U
                        INNER JOIN Departments D ON U.DeptID = D.DeptID
                        INNER JOIN Roles R ON U.RoleID = R.RoleID
                        WHERE U.UserID = @UID"
                    Dim params As New Dictionary(Of String, Object) From {{"@UID", item.Value}}
                    Dim userDt As DataTable = DB.GetData(sql, params)
                    If userDt.Rows.Count > 0 Then
                        dt.Rows.Add(userDt.Rows(0)("UserID"), userDt.Rows(0)("FullName"),
                                    userDt.Rows(0)("RoleName"), userDt.Rows(0)("DeptName"), "View")
                    End If
                End If
            End If
        Next

        Session("EditAccess") = dt
        rptDeptAccess.DataSource = dt
        rptDeptAccess.DataBind()
        RestorePermissions()
        pnlDeptUsers.Visible = False
    End Sub

    Protected Sub btnCloseDeptUsers_Click(sender As Object, e As EventArgs) Handles btnCloseDeptUsers.Click
        pnlDeptUsers.Visible = False
    End Sub

    Protected Sub lnkdelete_Click(sender As Object, e As EventArgs)
        Dim btn As LinkButton = CType(sender, LinkButton)
        Dim userID As String = btn.CommandArgument

        If Session("EditAccess") IsNot Nothing Then
            Dim dt As DataTable = CType(Session("EditAccess"), DataTable)
            Dim rows = dt.Select("ID='" & userID & "'")
            If rows.Length > 0 Then
                rows(0).Delete()
                dt.AcceptChanges()
            End If
            Session("EditAccess") = dt
            rptDeptAccess.DataSource = dt
            rptDeptAccess.DataBind()
            RestorePermissions()
        End If
    End Sub

    Private Sub SaveCurrentPermissions()
        If Session("EditAccess") Is Nothing Then Return
        Dim dt As DataTable = CType(Session("EditAccess"), DataTable)
        If Not dt.Columns.Contains("Permission") Then
            dt.Columns.Add("Permission", GetType(String))
        End If
        For Each item As RepeaterItem In rptDeptAccess.Items
            Dim ddl As DropDownList = CType(item.FindControl("ddlPermission"), DropDownList)
            If ddl IsNot Nothing Then
                Dim val As String = Request.Form(ddl.UniqueID)
                If Not String.IsNullOrEmpty(val) Then
                    dt.Rows(item.ItemIndex)("Permission") = val
                End If
            End If
        Next
        Session("EditAccess") = dt
    End Sub

    Private Sub RestorePermissions()
        If Session("EditAccess") Is Nothing Then Return
        Dim dt As DataTable = CType(Session("EditAccess"), DataTable)
        If Not dt.Columns.Contains("Permission") Then Return
        For Each item As RepeaterItem In rptDeptAccess.Items
            Dim ddl As DropDownList = CType(item.FindControl("ddlPermission"), DropDownList)
            If ddl IsNot Nothing Then
                Dim saved As String = dt.Rows(item.ItemIndex)("Permission").ToString()
                Dim li = ddl.Items.FindByValue(saved)
                If li IsNot Nothing Then li.Selected = True
            End If
        Next
    End Sub

    Private Sub RestoreSelectedUsers()
        If Session("EditAccess") Is Nothing Then Return
        Dim dt As DataTable = CType(Session("EditAccess"), DataTable)
        For Each item As ListItem In chblDeptUsers.Items
            If dt.Select("ID='" & item.Value & "'").Length > 0 Then
                item.Selected = True
            End If
        Next
    End Sub

    ' ─────────────────────────────────────────
    Protected Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        Dim docID As Integer = CInt(Session("EditDocID"))
        If docID = 0 Then Return

        ' 1. تحديث معلومات الدوكيمنت
        Dim sql As String = "
            UPDATE Documents SET
                DocumentName = @Name,
                DeptID       = @DeptID,
                ProgramID    = @ProgramID,
                CategoryID   = @CatID,
                AcademicYear = @AcYear,
                Description  = @Desc
            WHERE DocumentID = @DocID"

        Dim params As New Dictionary(Of String, Object) From {
            {"@Name", txtName.Text.Trim()},
            {"@DeptID", If(ddlDept.SelectedValue = "0" OrElse ddlDept.SelectedValue = "",
   DBNull.Value,
   CObj(CInt(ddlDept.SelectedValue)))}, {"@ProgramID", If(ProgramList.SelectedValue = "", DBNull.Value, CObj(CInt(ProgramList.SelectedValue)))},
            {"@CatID", If(CategoryList.SelectedValue = "", DBNull.Value, CObj(CInt(CategoryList.SelectedValue)))},
            {"@AcYear", yearList.SelectedValue},
            {"@Desc", txtdesc.Text.Trim()},
            {"@DocID", docID}
        }
        DB.Execute(sql, params)

        ' 2. لو في ملف جديد → Version جديدة
        If FileUpload.HasFile Then
            Dim uploadsFolder As String = Server.MapPath("~/Uploads/")
            If Not Directory.Exists(uploadsFolder) Then Directory.CreateDirectory(uploadsFolder)

            Dim fileExt As String = Path.GetExtension(FileUpload.FileName).ToLower()
            Dim uniqueName As String = Guid.NewGuid().ToString() & fileExt
            Dim fullPath As String = Path.Combine(uploadsFolder, uniqueName)
            Dim relativePath As String = "~/Uploads/" & uniqueName

            FileUpload.SaveAs(fullPath)

            ' استخراج النص
            Dim extractedText As String = ExtractText(fullPath, fileExt)

            ' رقم الـ Version الجديدة
            Dim newVersion As Integer = GetCurrentVersion(docID) + 1

            ' إضافة Version
            Dim sqlVer As String = "
                INSERT INTO Document_Versions (DocumentID, VersionNumber, FilePath, EditedBy, CreatedAt)
                VALUES (@DocID, @Ver, @Path, @By, GETDATE())"
            Dim paramsVer As New Dictionary(Of String, Object) From {
                {"@DocID", docID}, {"@Ver", newVersion},
                {"@Path", relativePath}, {"@By", CurrentUserID}
            }
            DB.Execute(sqlVer, paramsVer)

            ' تحديث الـ Document
            Dim sqlUpd As String = "
                UPDATE Documents SET
                    FilePath         = @Path,
                    CurrentVersion   = @Ver,
                    ExtractedText    = @ExtText
                WHERE DocumentID = @DocID"
            Dim paramsUpd As New Dictionary(Of String, Object) From {
                {"@Path", relativePath}, {"@Ver", newVersion},
                {"@ExtText", extractedText}, {"@DocID", docID}
            }
            DB.Execute(sqlUpd, paramsUpd)
        End If

        ' 3. تحديث الـ Task_Assignees لو جاي من Task
        If AssigneeID > 0 Then
            Dim sqlTask As String = "
    UPDATE Task_Assignees 
    SET Status = 'Done', 
        CompletedAt = GETDATE(),
        UploadedDocID = @DocID
    WHERE AssigneeID = @ID AND UserID = @UserID"
            Dim paramsTask As New Dictionary(Of String, Object) From {
    {"@ID", AssigneeID},
    {"@UserID", CurrentUserID},
    {"@DocID", docID}
}
            DB.Execute(sqlTask, paramsTask)
        End If

        Session("EditAccess") = Nothing
        Session("EditDocID") = Nothing
        Response.Redirect("Dashboard.aspx")
    End Sub

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Session("EditAccess") = Nothing
        Session("EditDocID") = Nothing
        Response.Redirect("Dashboard.aspx")
    End Sub

    ' ── Helper: رقم الـ Version الحالية ──
    Private Function GetCurrentVersion(docID As Integer) As Integer
        Dim sql As String = "SELECT CurrentVersion FROM Documents WHERE DocumentID = @DocID"
        Dim params As New Dictionary(Of String, Object) From {{"@DocID", docID}}
        Dim result = DB.ExecuteScalar(sql, params)
        Return If(result IsNot Nothing, CInt(result), 1)
    End Function

    ' ── استخراج النص من الملف ──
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
                    If String.IsNullOrWhiteSpace(text) Then text = OcrImage(filePath)

                Case ".jpg", ".jpeg", ".png", ".tiff", ".bmp"
                    text = OcrImage(filePath)

                Case ".xlsx", ".xls"
                    text = ExtractExcelText(filePath)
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

    Private Sub LoadAcademicYears()
        Dim currentYear As Integer = Date.Now.Year
        yearList.Items.Clear()
        For i As Integer = currentYear - 4 To currentYear + 2
            Dim label As String = i.ToString() & "/" & (i + 1).ToString()
            yearList.Items.Add(New ListItem(label, label))
        Next
        ' نختار السنة المحفوظة
        Dim savedYear As String = If(Session("EditAcYear") IsNot Nothing,
                                      Session("EditAcYear").ToString(), "")
        If savedYear <> "" Then
            Dim found = yearList.Items.FindByValue(savedYear)
            If found IsNot Nothing Then found.Selected = True
        End If
    End Sub

End Class