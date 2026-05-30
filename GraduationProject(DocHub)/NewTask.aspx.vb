Imports System.Data
Imports System.Data.SqlClient
Imports System.Web.UI.WebControls
Imports Newtonsoft.Json

Imports System.Net.Mail
Imports System.Net

Public Class NewTask
    Inherits System.Web.UI.Page

    ' ─── Connection String ───────────────────────────────────────────────────
    Private ReadOnly CS As String = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString

    ' ─── Current User Info (set once in Page_Load) ────────────────────────────
    Private Property CurrentUserID As Integer
    Private Property CurrentRoleID As Integer
    Private Property CurrentDeptID As Integer   ' 0 if no dept (Dean/VD/Quality)

    ' RoleIDs  (match your Roles table)
    Private Const ROLE_DEAN As Integer = 1
    Private Const ROLE_VICE_DEAN As Integer = 2
    Private Const ROLE_VICE_DEAN_QUALITY As Integer = 3
    Private Const ROLE_QUALITY_OFFICE As Integer = 4
    Private Const ROLE_DEPT_HEAD As Integer = 5
    Private Const ROLE_LIAISON As Integer = 6
    Private Const ROLE_STAFF As Integer = 7

    ' ─── Page_Load ────────────────────────────────────────────────────────────
    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load

        ' Load current user from session
        CurrentUserID = CInt(Session("UserID"))
        CurrentRoleID = CInt(Session("RoleID"))
        CurrentDeptID = If(Session("DeptID") IsNot Nothing AndAlso Session("DeptID").ToString() <> "", CInt(Session("DeptID")), 0)

        If Not IsPostBack Then
            LoadCategories()
            LoadCategoryOfTask()
            LoadReminderPeriods()
            LoadDepartments()
            LoadPrograms(Nothing)   ' load all programs initially (filtered by dept later)
            LoadLiaisonList()       ' default access list (empty until dept selected)
        Else
            If CurrentRoleID = ROLE_DEPT_HEAD OrElse CurrentRoleID = ROLE_LIAISON Then
                If hfSelectedDepts.Value = "" Then
                    hfSelectedDepts.Value = CurrentDeptID.ToString()
                End If
            End If

            If Page.Request.Form("__EVENTTARGET") <> btnAddPerson.UniqueID AndAlso
   Page.Request.Form("__EVENTTARGET") <> btnSend.UniqueID AndAlso
   Not ScriptManager1.IsInAsyncPostBack Then
                LoadLiaisonListFor(hfSelectedDepts.Value)
            End If
            LoadPrograms(hfSelectedDepts.Value)
            LoadPersonList("")
        End If
    End Sub

    ' =========================================================================
    '  DROPDOWNS
    ' =========================================================================

    Private Sub LoadCategories()
        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName", cn)
            cn.Open()
            CategoryList.DataSource = cmd.ExecuteReader()
            CategoryList.DataTextField = "CategoryName"
            CategoryList.DataValueField = "CategoryID"
            CategoryList.DataBind()
        End Using
        CategoryList.Items.Insert(0, New ListItem("-- Select --", ""))
    End Sub

    Private Sub LoadCategoryOfTask()
        ' "Edit Document" option triggers showing the target-doc dropdown
        ddlCategoryOfTask.Items.Clear()
        ddlCategoryOfTask.Items.Add(New ListItem("-- Select --", ""))
        ddlCategoryOfTask.Items.Add(New ListItem("Upload New Document", "upload"))
        ddlCategoryOfTask.Items.Add(New ListItem("Edit Document", "edit"))
        ddlCategoryOfTask.Items.Add(New ListItem("Review Link", "review"))
    End Sub

    Private Sub LoadReminderPeriods()
        ddlReminderPeriod.Items.Clear()
        ddlReminderPeriod.Items.Add(New ListItem("-- Select --", ""))
        ddlReminderPeriod.Items.Add(New ListItem("Hour(s)", "hour"))
        ddlReminderPeriod.Items.Add(New ListItem("Day(s)", "day"))
        ddlReminderPeriod.Items.Add(New ListItem("Week(s)", "week"))
    End Sub

    ' =========================================================================
    '  DEPARTMENTS
    ' =========================================================================


    Private Sub LoadDepartments()
        Dim sql As String

        If IsUpperManagement() OrElse CurrentRoleID = ROLE_LIAISON Then
            sql = "SELECT DeptID AS DeptCode, DeptName FROM Departments ORDER BY DeptName"
        Else
            sql = "SELECT DeptID AS DeptCode, DeptName FROM Departments WHERE DeptID = @did"
        End If

        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand(sql, cn)
            If Not IsUpperManagement() AndAlso CurrentRoleID <> ROLE_LIAISON Then
                cmd.Parameters.AddWithValue("@did", CurrentDeptID)
            End If
            cn.Open()
            repDepts.DataSource = cmd.ExecuteReader()
            repDepts.DataBind()
        End Using

    End Sub

    ' =========================================================================
    '  PROGRAMS  (called on postback when dept selection changes)
    ' =========================================================================

    Private Sub LoadPrograms(selectedDeptCodes As String)
        ' selectedDeptCodes = comma-separated DeptIDs from hfSelectedDepts
        Dim sql As String

        If String.IsNullOrWhiteSpace(selectedDeptCodes) Then
            ' No dept selected yet — show nothing
            repPrograms.DataSource = Nothing
            repPrograms.DataBind()
            Return
        End If

        ' Safely convert to integers to avoid SQL injection
        Dim ids = selectedDeptCodes.Split(","c) _
                    .Select(Function(x) x.Trim()) _
                    .Where(Function(x) Integer.TryParse(x, Nothing)) _
                    .ToArray()

        If ids.Length = 0 Then
            repPrograms.DataSource = Nothing
            repPrograms.DataBind()
            Return
        End If

        Dim inClause = String.Join(",", ids)
        sql = $"SELECT p.ProgramID AS ProgramCode, p.ProgramName, d.DeptName AS DeptCode
                FROM Programs p
                JOIN Departments d ON d.DeptID = p.DeptID
                WHERE p.DeptID IN ({inClause})
                ORDER BY d.DeptName, p.ProgramName"

        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand(sql, cn)
            cn.Open()
            repPrograms.DataSource = cmd.ExecuteReader()
            repPrograms.DataBind()
        End Using
    End Sub

    ' =========================================================================
    '  ACCESS LIST  (Liaison repeater — appears when dept is toggled)
    ' =========================================================================

    Private Sub LoadLiaisonList()
        LoadLiaisonListFor(hfSelectedDepts.Value)
    End Sub

    Private Sub LoadLiaisonListFor(selectedDeptCodes As String)

        If String.IsNullOrWhiteSpace(selectedDeptCodes) Then
            repLiaison.DataSource = Nothing
            repLiaison.DataBind()
            upLiaison.Update()
            Return
        End If

        Dim ids = selectedDeptCodes.Split(","c) _
                    .Select(Function(x) x.Trim()) _
                    .Where(Function(x) Integer.TryParse(x, Nothing)) _
                    .ToArray()

        If ids.Length = 0 Then
            repLiaison.DataSource = Nothing
            repLiaison.DataBind()
            upLiaison.Update()
            Return
        End If

        Dim inClause = String.Join(",", ids)
        Dim sql As String

        Select Case CurrentRoleID

            Case ROLE_DEAN, ROLE_VICE_DEAN, ROLE_VICE_DEAN_QUALITY, ROLE_QUALITY_OFFICE
                sql = $"SELECT u.UserID,
                   u.FullName AS LiaisonName,
                   r.RoleName AS LiaisonRole,
                   d.DeptName AS DeptCode
            FROM Users u
            JOIN Roles r ON r.RoleID = u.RoleID
            JOIN Departments d ON d.DeptID = u.DeptID
            WHERE u.DeptID IN ({inClause})
            ORDER BY d.DeptName, u.FullName"


                ' Liaison: show liaison officers of selected depts + staff of OWN dept
            Case ROLE_LIAISON
                sql = $"SELECT u.UserID,
               u.FullName AS LiaisonName,
               r.RoleName AS LiaisonRole,
               d.DeptName AS DeptCode
        FROM Users u
        JOIN Roles r ON r.RoleID = u.RoleID
        JOIN Departments d ON d.DeptID = u.DeptID
        WHERE u.UserID <> {CurrentUserID}
          AND (
              (u.RoleID = {ROLE_LIAISON} AND u.DeptID IN ({inClause}))
           OR (u.RoleID IN ({ROLE_STAFF},{ROLE_DEPT_HEAD}) AND u.DeptID = {CurrentDeptID} AND {CurrentDeptID} IN ({inClause}))
          )
        ORDER BY d.DeptName, u.FullName"

            Case ROLE_DEPT_HEAD
                ' Dept Head: show only staff of own dept
                sql = $"SELECT u.UserID,
                               u.FullName AS LiaisonName,
                               r.RoleName AS LiaisonRole,
                               d.DeptName AS DeptCode
                        FROM Users u
                        JOIN Roles r ON r.RoleID = u.RoleID
                        JOIN Departments d ON d.DeptID = u.DeptID
                        WHERE u.RoleID = {ROLE_STAFF}
                          AND u.DeptID = {CurrentDeptID}
                        ORDER BY u.FullName"

            Case Else
                repLiaison.DataSource = Nothing
                repLiaison.DataBind()
                upLiaison.Update()
                Return
        End Select

        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand(sql, cn)
            cn.Open()
            repLiaison.DataSource = cmd.ExecuteReader()
            repLiaison.DataBind()
        End Using

        upLiaison.Update()
    End Sub

    ' =========================================================================
    '  DEPARTMENT TOGGLE  (AsyncPostBack trigger from hfSelectedDepts)
    ' =========================================================================

    ' This fires when upLiaison gets __doPostBack'd from JS toggleDept()
    Protected Sub upLiaison_Load(sender As Object, e As EventArgs) Handles upLiaison.Load
        If ScriptManager1.IsInAsyncPostBack AndAlso
       ScriptManager1.AsyncPostBackSourceElementID = upLiaison.ClientID Then
            Dim depts = Page.Request.Form("__EVENTARGUMENT")
            If Not String.IsNullOrWhiteSpace(depts) Then
                hfSelectedDepts.Value = depts
            End If
            LoadPrograms(hfSelectedDepts.Value)
            LoadLiaisonListFor(hfSelectedDepts.Value)
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "restore",
            "setTimeout(pageLoad, 50);", True)
        End If
    End Sub

    ' =========================================================================
    '  TARGET DOCUMENT DROPDOWN  (for "Edit Document" category)
    ' =========================================================================

    ' Called from client-side when ddlCategoryOfTask changes to "edit"
    ' Wire this up via AutoPostBack on ddlCategoryOfTask
    Protected Sub ddlCategoryOfTask_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ddlCategoryOfTask.SelectedIndexChanged

        Dim cat = ddlCategoryOfTask.SelectedValue


        If cat = "edit" Then
            LoadTargetDocuments()
        End If

        ScriptManager.RegisterStartupScript(Me, GetType(Page), "handleCat",
        $"handleCategoryOfTask('{cat}');", True)
    End Sub

    Private Sub LoadTargetDocuments()
        Dim sql As String

        Select Case CurrentRoleID
            Case ROLE_DEAN, ROLE_VICE_DEAN, ROLE_VICE_DEAN_QUALITY, ROLE_QUALITY_OFFICE
                sql = "SELECT  d.DocumentID, d.DocumentName,
                          CONVERT(VARCHAR(10), d.UploadDate, 103) AS UploadDate
                   FROM Documents d
                   WHERE d.IsDeleted = 0
                   ORDER BY d.DocumentName"
            Case ROLE_LIAISON
                sql = "SELECT DISTINCT d.DocumentID, d.DocumentName,
              CONVERT(VARCHAR(10), d.UploadDate, 103) AS UploadDate
           FROM Documents d
           LEFT JOIN Document_Access da ON da.DocumentID = d.DocumentID
           WHERE d.IsDeleted = 0
             AND (
                 d.UploadedBy = @uid
                 OR (da.UserID = @uid AND da.AccessLevel = 'Full')
                 OR da.UserID IN (SELECT UserID FROM Users WHERE DeptID = @did)
             )
           ORDER BY d.DocumentName"
            Case ROLE_DEPT_HEAD
                sql = "SELECT  d.DocumentID, d.DocumentName,
                          CONVERT(VARCHAR(10), d.UploadDate, 103) AS UploadDate
                   FROM Documents d
                   WHERE d.IsDeleted = 0
                     AND (d.UploadedBy = @uid
                          OR EXISTS (
                              SELECT 1 FROM Document_Access da
                              WHERE da.DocumentID = d.DocumentID
                                AND da.UserID = @uid

                                AND da.AccessLevel = 'Full Access'
                          ))
                   ORDER BY d.DocumentName"

            Case Else
                repDocList.DataSource = Nothing
                repDocList.DataBind()
                Return
        End Select

        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand(sql, cn)
            cmd.Parameters.AddWithValue("@uid", CurrentUserID)
            If CurrentRoleID = ROLE_LIAISON Then
                cmd.Parameters.AddWithValue("@did", CurrentDeptID)
            End If
            cn.Open()
            repDocList.DataSource = cmd.ExecuteReader()
            repDocList.DataBind()
        End Using
    End Sub


    ' =========================================================================
    '  PERSON SEARCH POPUP
    ' =========================================================================
    Private Sub LoadPersonList(term As String)
        Dim sql As String
        Select Case CurrentRoleID
            Case ROLE_DEAN, ROLE_VICE_DEAN, ROLE_VICE_DEAN_QUALITY, ROLE_QUALITY_OFFICE
                sql = "SELECT u.UserID AS PersonID, u.FullName AS PersonName, r.RoleName AS PersonRole, d.DeptName
               FROM Users u JOIN Roles r ON r.RoleID = u.RoleID
               LEFT JOIN Departments d ON d.DeptID = u.DeptID
           WHERE (u.FullName LIKE @t OR r.RoleName LIKE @t)
             AND u.UserID <> @uid
           ORDER BY u.FullName"
            Case ROLE_LIAISON
                sql = $"SELECT u.UserID AS PersonID, u.FullName AS PersonName, r.RoleName AS PersonRole, d.DeptName
        FROM Users u JOIN Roles r ON r.RoleID = u.RoleID
        LEFT JOIN Departments d ON d.DeptID = u.DeptID
        WHERE (u.FullName LIKE @t OR r.RoleName LIKE @t)
          AND u.UserID <> @uid
          AND (u.RoleID = {ROLE_LIAISON}
               OR (u.RoleID IN ({ROLE_STAFF},{ROLE_DEPT_HEAD}) AND u.DeptID = {CurrentDeptID}))
        ORDER BY u.FullName"
            Case ROLE_DEPT_HEAD
                sql = $"SELECT u.UserID AS PersonID, u.FullName AS PersonName, r.RoleName AS PersonRole, d.DeptName
        FROM Users u JOIN Roles r ON r.RoleID = u.RoleID
        LEFT JOIN Departments d ON d.DeptID = u.DeptID
        WHERE (u.FullName LIKE @t OR r.RoleName LIKE @t)
          AND u.UserID <> @uid
          AND u.RoleID = {ROLE_STAFF}
          AND u.DeptID = {CurrentDeptID}
        ORDER BY u.FullName"
            Case Else
                repPersonList.DataSource = Nothing
                repPersonList.DataBind()
                Return
        End Select

        Using cn As New SqlConnection(CS)
            Dim cmd As New SqlCommand(sql, cn)
            cmd.Parameters.AddWithValue("@t", "%" & term & "%")
            cmd.Parameters.AddWithValue("@uid", CurrentUserID)
            cn.Open()
            repPersonList.DataSource = cmd.ExecuteReader()
            repPersonList.DataBind()
        End Using
    End Sub
    Protected Sub txtPersonSearch_TextChanged(sender As Object, e As EventArgs) Handles txtPersonSearch.TextChanged

        LoadPersonList(txtPersonSearch.Text.Trim())
        upPersonSearch.Update()

    End Sub

    ' =========================================================================
    '  SAVE TASK  (btnSend Click)
    ' =========================================================================

    Protected Sub btnSend_Click(sender As Object, e As EventArgs) Handles btnSend.Click

        ' ── التحقق من الحقول الأساسية ────────────────────────────────────────
        If txtName.Text.Trim() = "" OrElse
       CategoryList.SelectedValue = "" OrElse
       ddlCategoryOfTask.SelectedValue = "" OrElse
       txtDate.Text = "" OrElse
       txtEvery.Text = "" OrElse
       ddlReminderPeriod.SelectedValue = "" OrElse
       txtInstruction.Text.Trim() = "" Then
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
            "Swal.fire({icon:'warning',title:'Missing Fields',text:'Please fill in all required fields.'});", True)
            Return
        End If

        Dim categoryID As Integer
        Dim reminderEvery As Integer
        If Not Integer.TryParse(CategoryList.SelectedValue, categoryID) OrElse
       Not Integer.TryParse(txtEvery.Text, reminderEvery) Then
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
            "Swal.fire({icon:'warning',title:'Invalid Input',text:'Please enter valid numeric values.'});", True)
            Return
        End If

        Dim deadline As Date
        If Not Date.TryParse(txtDate.Text, deadline) Then
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
            "Swal.fire({icon:'warning',title:'Invalid Date',text:'Please enter a valid deadline date.'});", True)
            Return
        End If

        ' ── التحقق من القسم والبرنامج ────────────────────────────────────────
        If Not IsUpperManagement() Then
            If hfSelectedDepts.Value = "" Then
                ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
        "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one department.'});", True)
                Return
            End If

            If hfSelectedPrograms.Value = "" Then
                ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
        "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one program.'});", True)
                Return
            End If
        Else
            If hfSelectedPrograms.Value = "" Then
                ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
        "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select at least one program.'});", True)
                Return
            End If
        End If
        ' ── تعريف المتغير
        ' ── تعريف المتغيرات ───────────────────────────────────────────────────
        Dim taskName = txtName.Text.Trim()
        Dim taskCat = ddlCategoryOfTask.SelectedValue
        Dim reminderUnit = ddlReminderPeriod.SelectedValue
        Dim instructions = txtInstruction.Text.Trim()
        Dim taskLink = If(taskCat = "review", link.Text.Trim(), Nothing)
        Dim targetDocID As Integer? = Nothing

        If taskCat = "edit" AndAlso hfSelectedDocID.Value <> "" Then
            targetDocID = CInt(hfSelectedDocID.Value)
        End If

        Dim programIDs = hfSelectedPrograms.Value _
                        .Split(","c) _
                        .Select(Function(x) x.Trim()) _
                        .Where(Function(x) Integer.TryParse(x, Nothing)) _
                        .Select(Function(x) CInt(x)) _
                        .ToList()

        ' ── التحقق من الأشخاص ────────────────────────────────────────────────
        Dim removedIDs = hfRemovedPersons.Value _
    .Split(","c) _
    .Where(Function(x) x.Trim() <> "") _
    .Select(Function(x) x.Trim()) _
    .ToList()

        Dim liaisonAccess As New List(Of AccessItem)()
        For Each item As RepeaterItem In repLiaison.Items
            Dim hfID = CType(item.FindControl("hfLiaisonID"), HiddenField)
            If hfID IsNot Nothing AndAlso Not removedIDs.Contains(hfID.Value) Then
                liaisonAccess.Add(New AccessItem() With {
            .PersonID = CInt(hfID.Value),
            .AccessLevel = "View"
        })
            End If
        Next

        Dim manualAccess As New List(Of AccessItem)()
        If hfAccessListJSON.Value <> "" Then
            Try
                manualAccess = JsonConvert.DeserializeObject(Of List(Of AccessItem))(hfAccessListJSON.Value)
            Catch
                manualAccess = New List(Of AccessItem)()
            End Try
        End If

        If liaisonAccess.Count = 0 AndAlso manualAccess.Count = 0 Then
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
            "Swal.fire({icon:'warning',title:'Missing Assignment',text:'Please assign at least one person to this task.'});", True)
            Return
        End If


        ' التحقق من اختيار دوكيمنت لو كانت edit
        If taskCat = "edit" AndAlso hfSelectedDocID.Value = "" Then
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
        "Swal.fire({icon:'warning',title:'Missing Selection',text:'Please select a document to edit.'});", True)
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "showDoc",
        "document.getElementById('divTargetDoc').style.display='block';", True)
            Return
        End If
        ' ── Save to DB ────────────────────────────────────────────────────────
        Using cn As New SqlConnection(CS)
            cn.Open()
            Dim tx = cn.BeginTransaction()

            Try
                Dim cmdTask As New SqlCommand(
                "INSERT INTO Document_Tasks
                    (RequestedDocName, Instructions, Deadline, ReminderEvery, ReminderUnit,
                     MicrosoftFormLink, CreatedBy, CreatedAt, CategoryID)
                 OUTPUT INSERTED.TaskID
                 VALUES (@name,@inst,@dl,@rev,@ru,@link,@by,GETDATE(),@cat)", cn, tx)

                cmdTask.Parameters.AddWithValue("@name", taskName)
                cmdTask.Parameters.AddWithValue("@inst", instructions)
                cmdTask.Parameters.AddWithValue("@dl", deadline)
                cmdTask.Parameters.AddWithValue("@rev", reminderEvery)
                cmdTask.Parameters.AddWithValue("@ru", reminderUnit)
                cmdTask.Parameters.AddWithValue("@link", If(taskLink, CObj(DBNull.Value)))
                cmdTask.Parameters.AddWithValue("@by", CurrentUserID)
                cmdTask.Parameters.AddWithValue("@cat", categoryID)

                Dim newTaskID = CInt(cmdTask.ExecuteScalar())

                For Each pid In programIDs
                    Dim cmdProg As New SqlCommand(
                    "INSERT INTO Task_Programs (TaskID, ProgramID) VALUES (@t,@p)", cn, tx)
                    cmdProg.Parameters.AddWithValue("@t", newTaskID)
                    cmdProg.Parameters.AddWithValue("@p", pid)
                    cmdProg.ExecuteNonQuery()
                Next

                Dim allAssignees As New List(Of AccessItem)()
                If liaisonAccess IsNot Nothing Then allAssignees.AddRange(liaisonAccess)
                If manualAccess IsNot Nothing Then allAssignees.AddRange(manualAccess)

                For Each a In allAssignees
                    Dim canRead As Boolean = True
                    Dim canDownload As Boolean = False
                    Dim canEdit As Boolean = False
                    Dim canDelete As Boolean = False
                    Dim canUpload As Boolean = False

                    Select Case taskCat
                        Case "upload"
                            canUpload = True
                        Case "edit"
                            canEdit = True
                    End Select

                    Dim cmdA As New SqlCommand(
                 "INSERT INTO Task_Assignees
                      (TaskID, UserID, CanRead, CanUpload, CanEdit, CanDownload, CanDelete,
                         Status, TargetDocumentID)
                    VALUES
                     (@tid,@uid,@cr,@cu,@ce,@cd,@cdel,'Pending',@tdoc)", cn, tx)

                    cmdA.Parameters.AddWithValue("@tid", newTaskID)
                    cmdA.Parameters.AddWithValue("@uid", a.PersonID)
                    cmdA.Parameters.AddWithValue("@cr", canRead)
                    cmdA.Parameters.AddWithValue("@cu", canUpload)
                    cmdA.Parameters.AddWithValue("@ce", canEdit)
                    cmdA.Parameters.AddWithValue("@cd", canDownload)
                    cmdA.Parameters.AddWithValue("@cdel", canDelete)
                    cmdA.Parameters.AddWithValue("@tdoc", If(targetDocID.HasValue, CObj(targetDocID.Value), DBNull.Value))
                    cmdA.ExecuteNonQuery()

                    ' ── حفظ الإشعار في DB ──
                    Dim notifMsg = $"You have been assigned a new task: ""{taskName}"". Deadline: {deadline:dd/MM/yyyy}"
                    SaveNotification(cn, tx, a.PersonID, newTaskID, notifMsg)

                    ' ── إرسال إيميل ──
                    SendEmailNotification(a.PersonID, taskName, deadline, instructions)

                Next

                tx.Commit()

                ScriptManager.RegisterStartupScript(Me, GetType(Page), "swal",
                "Swal.fire({icon:'success',title:'Task Created',text:'The task has been sent successfully.',confirmButtonText:'OK'}).then(()=>{ window.location='Dashboard.aspx'; });", True)

            Catch ex As Exception
                tx.Rollback()
                ScriptManager.RegisterStartupScript(Me, GetType(Page), "err",
                $"Swal.fire({{icon:'error',title:'Error',text:'{ex.Message.Replace("'", "\'")}'}});", True)
            End Try
        End Using

    End Sub
    ' =========================================================================
    '  CANCEL
    ' =========================================================================

    Protected Sub btnCancel_Click(sender As Object, e As EventArgs) Handles btnCancel.Click
        Response.Redirect("TaskList.aspx")
    End Sub

    ' =========================================================================
    '  HELPERS
    ' =========================================================================
    Protected Sub btnAddPerson_Click(sender As Object, e As EventArgs) Handles btnAddPerson.Click
        hfAccessListJSON.Value = Request.Form(hfAccessListJSON.UniqueID)
        txtPersonSearch.Text = ""
        LoadPersonList("")
        upPersonSearch.Update()
        ScriptManager.RegisterStartupScript(Me, GetType(Page), "openPopup",
    "document.getElementById('addPersonPopup').style.display='flex';", True)
    End Sub
    Private Function IsUpperManagement() As Boolean
        Return CurrentRoleID = ROLE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN OrElse
               CurrentRoleID = ROLE_VICE_DEAN_QUALITY OrElse
               CurrentRoleID = ROLE_QUALITY_OFFICE
    End Function



    Protected Sub upPersonSearch_Load(sender As Object, e As EventArgs) Handles upPersonSearch.Load
        If ScriptManager1.IsInAsyncPostBack AndAlso
       ScriptManager1.AsyncPostBackSourceElementID = upPersonSearch.ClientID Then
            LoadPersonList("")
            upPersonSearch.Update()
        End If
    End Sub

    Public Class AccessItem
        Public Property PersonID As Integer
        Public Property AccessLevel As String
    End Class


    Private Sub SaveNotification(cn As SqlConnection, tx As SqlClient.SqlTransaction,
                              assigneeUserID As Integer, taskID As Integer, message As String)
        Dim cmd As New SqlCommand(
            "INSERT INTO Notifications (UserID, AssigneeID, Message, Type, IsRead, CreatedAt)
         VALUES (@uid, @aid, @msg, 'NewTask', 0, GETDATE())", cn, tx)
        cmd.Parameters.AddWithValue("@uid", CurrentUserID)      ' اللي عمل التاسك
        cmd.Parameters.AddWithValue("@aid", assigneeUserID)     ' اللي عليه التاسك
        cmd.Parameters.AddWithValue("@msg", message)
        cmd.ExecuteNonQuery()
    End Sub


    Private Sub SendEmailNotification(assigneeUserID As Integer, taskName As String,
                                   deadline As Date, instructions As String)
        Try
            Dim email As String = ""
            Dim fullName As String = ""

            ' ← connection منفصل بدون tx
            Using cn2 As New SqlConnection(CS)
                Dim cmd As New SqlCommand(
                "SELECT Email, FullName FROM Users WHERE UserID = @uid", cn2)
                cmd.Parameters.AddWithValue("@uid", assigneeUserID)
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
            mail.Subject = $"New Task Assigned: {taskName}"
            mail.IsBodyHtml = True
            mail.Body = $"
            <div style='font-family:sans-serif;padding:20px;'>
                <h3 style='color:#0a2241;'>Hello {fullName},</h3>
                <p>You have been assigned a new task:</p>
                <table style='border-collapse:collapse;width:100%;'>
                    <tr><td style='padding:8px;font-weight:bold;'>Task:</td>
                        <td style='padding:8px;'>{taskName}</td></tr>
                    <tr style='background:#f5f5f5;'><td style='padding:8px;font-weight:bold;'>Deadline:</td>
                        <td style='padding:8px;'>{deadline:dd/MM/yyyy}</td></tr>
                    <tr><td style='padding:8px;font-weight:bold;'>Instructions:</td>
                        <td style='padding:8px;'>{instructions}</td></tr>
                </table>
                <p style='color:#888;margin-top:20px;'>DocHub System</p>
            </div>"

            Dim smtp As New SmtpClient("smtp.gmail.com", 587)
            smtp.EnableSsl = True
            smtp.Credentials = New NetworkCredential("rayatwaissi12@gmail.com", "clzz mzpt qhay ubvy")
            smtp.Send(mail)

        Catch ex As Exception
            ScriptManager.RegisterStartupScript(Me, GetType(Page), "emailErr",
        $"console.log('Email Error: {ex.Message.Replace("'", "")}');", True)
        End Try
    End Sub


End Class