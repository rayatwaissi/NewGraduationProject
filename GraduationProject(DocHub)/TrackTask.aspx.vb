Imports System.Data
Imports System.Data.SqlClient
Imports System.Configuration

Public Class TrackTask
    Inherits System.Web.UI.Page

    Private Const PageSize As Integer = 3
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

    Private ReadOnly Property CanSeeAll As Boolean
        Get
            Return CurrentRoleID <= 4
        End Get
    End Property

    Private ReadOnly Property IsDeptHead As Boolean
        Get
            Return CurrentRoleID = 5
        End Get
    End Property

    Private ReadOnly Property IsQualityLiaison As Boolean
        Get
            Return CurrentRoleID = 6
        End Get
    End Property
    ' ───────────────────────────────────────────────
    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        If CurrentUserID = 0 Then
            Response.Redirect("Login.aspx")
            Return
        End If
        If Not IsPostBack Then
            Session("TrackPage") = 1
            Session("TrackSearch") = ""
            LoadTasks("")
        End If
    End Sub

    ' ───────────────────────────────────────────────
    Private Function GetTotalCount(search As String, conn As SqlConnection) As Integer
        Dim sql As String = "
            SELECT COUNT(DISTINCT dt.TaskID)
            FROM Document_Tasks dt
            WHERE 1=1
            " & If(Not CanSeeAll, "AND dt.DeptID = @DeptID", "") & "
            " & If(search <> "", "AND dt.RequestedDocName LIKE @Search", "")

        Using cmd As New SqlCommand(sql, conn)
            cmd.CommandTimeout = 60
            If Not CanSeeAll Then cmd.Parameters.AddWithValue("@DeptID", CurrentDeptID)
            If search <> "" Then cmd.Parameters.AddWithValue("@Search", "%" & search & "%")
            Return CInt(cmd.ExecuteScalar())
        End Using
    End Function

    ' ───────────────────────────────────────────────
    Private Sub LoadTasks(search As String)

        Dim offset As Integer = (CInt(Session("TrackPage")) - 1) * PageSize
        Dim totalCount As Integer = 0
        Dim tasks As New DataTable()


        Dim sqlWhere As String = "WHERE 1=1 "
        If IsDeptHead Then
            ' رئيس القسم: بس التاسكات اللي هو أنشأها
            sqlWhere &= "AND dt.CreatedBy = @UserID AND dt.DeptID = @DeptID "
        ElseIf IsQualityLiaison Then
            ' ضابط الارتباط: كل تاسكات قسمه بغض النظر مين أنشأها
            sqlWhere &= "AND dt.DeptID = @DeptID "
        End If
        If search <> "" Then
            sqlWhere &= "AND dt.RequestedDocName LIKE @Search "
        End If

        Dim sql As String = "
    SELECT
        dt.TaskID,
        dt.RequestedDocName,
        dt.Deadline,
        dt.MicrosoftFormLink,
        p.ProgramName,
        c.CategoryName,
        d.DeptName,
        u.FullName AS CreatedByName,
        COUNT(ta.AssigneeID) AS TotalAssignees,
        SUM(CASE WHEN ta.Status='Done' THEN 1 ELSE 0 END) AS DoneAssignees,
        COUNT(*) OVER() AS TotalCount
         FROM Document_Tasks dt
         LEFT JOIN Programs       p  ON dt.ProgramID = p.ProgramID
         LEFT JOIN Categories    c  ON dt.CategoryID = c.CategoryID
         LEFT JOIN Departments    d  ON dt.DeptID    = d.DeptID
         LEFT JOIN Users          u  ON dt.CreatedBy = u.UserID
          LEFT JOIN Task_Assignees ta ON ta.TaskID    = dt.TaskID
          " & sqlWhere & "
               GROUP BY dt.TaskID, dt.RequestedDocName, dt.Deadline,
             dt.MicrosoftFormLink, p.ProgramName, c.CategoryName,d.DeptName, u.FullName
              ORDER BY dt.Deadline ASC
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY"
        Using conn As New SqlConnection(ConnStr)
            conn.Open()

            ' ── أولاً: نجيب العدد بـ query منفصلة خفيفة ──
            totalCount = GetTotalCount(search, conn)

            If totalCount = 0 Then
                pnlNoTasks.Visible = True
                rptTasks.Visible = False
                btnPrev.Visible = False
                btnNext.Visible = False
                lblPageInfo.Text = ""
                Return
            End If

            ' ── ثانياً: نجيب الـ tasks للصفحة الحالية فقط ──
            Using cmd As New SqlCommand(sql, conn)
                cmd.CommandTimeout = 60
                If IsDeptHead Then
                    cmd.Parameters.AddWithValue("@UserID", CurrentUserID)
                    cmd.Parameters.AddWithValue("@DeptID", CurrentDeptID)
                ElseIf IsQualityLiaison Then
                    cmd.Parameters.AddWithValue("@DeptID", CurrentDeptID)
                End If
                If search <> "" Then
                    cmd.Parameters.AddWithValue("@Search", "%" & search & "%")
                End If
                cmd.Parameters.AddWithValue("@Offset", offset)
                cmd.Parameters.AddWithValue("@PageSize", PageSize)
                Using da As New SqlDataAdapter(cmd)
                    da.Fill(tasks)
                End Using
            End Using
        End Using

        ' ── Assignees بـ query واحدة لكل الصفحة ──
        Dim taskIDs As New List(Of String)
        For Each row As DataRow In tasks.Rows
            taskIDs.Add(row("TaskID").ToString())
        Next

        Dim assigneesMap = LoadAssigneesBatch(taskIDs)

        ' ── نحط الـ map في ViewState بدل Session ──
        ViewState("AssigneesMap") = Nothing
        Session("AssigneesMap") = assigneesMap

        pnlNoTasks.Visible = False
        rptTasks.Visible = True
        rptTasks.DataSource = tasks
        rptTasks.DataBind()

        ' ── Pagination ──
        Dim totalPages As Integer = CInt(Math.Ceiling(totalCount / PageSize))
        Dim currentPage As Integer = CInt(Session("TrackPage"))
        btnPrev.Visible = (currentPage > 1)
        btnNext.Visible = (currentPage < totalPages)
        lblPageInfo.Text = "Page " & currentPage & " of " & totalPages
    End Sub

    ' ───────────────────────────────────────────────
    Private Function LoadAssigneesBatch(taskIDs As List(Of String)) As Dictionary(Of Integer, DataTable)
        Dim result As New Dictionary(Of Integer, DataTable)
        If taskIDs.Count = 0 Then Return result

        Dim safeIDs As New List(Of String)
        For Each id As String In taskIDs
            Dim n As Integer
            If Integer.TryParse(id, n) Then safeIDs.Add(n.ToString())
        Next
        If safeIDs.Count = 0 Then Return result

        Dim sql As String = "
            SELECT
                ta.TaskID,
                ta.AssigneeID,
                ta.CompletedAt,
                ta.TargetDocumentID,
                u.FullName,
                ta.CanUpload,
                ta.CanEdit,
                ta.Status,
                ta.UploadedDocID,
                doc.DocumentName AS UploadedDocName,
                dt.MicrosoftFormLink AS FormLink
            FROM Task_Assignees ta
            INNER JOIN Users           u   ON ta.UserID        = u.UserID
            INNER JOIN Document_Tasks  dt  ON ta.TaskID        = dt.TaskID
            LEFT  JOIN Documents       doc ON ta.UploadedDocID = doc.DocumentID
            WHERE ta.TaskID IN (" & String.Join(",", safeIDs) & ")
            ORDER BY ta.TaskID, u.FullName"

        Using conn As New SqlConnection(ConnStr)
            conn.Open()
            Using cmd As New SqlCommand(sql, conn)
                cmd.CommandTimeout = 60
                Dim allRows As New DataTable()
                Using da As New SqlDataAdapter(cmd)
                    da.Fill(allRows)
                End Using

                For Each sid As String In safeIDs
                    Dim tid As Integer = CInt(sid)
                    Dim tbl As DataTable = allRows.Clone()
                    For Each r As DataRow In allRows.Select("TaskID = " & tid)
                        tbl.ImportRow(r)
                    Next
                    result(tid) = tbl
                Next
            End Using
        End Using

        Return result
    End Function

    ' ───────────────────────────────────────────────
    Protected Sub rptTasks_ItemDataBound(sender As Object, e As RepeaterItemEventArgs)
        If e.Item.ItemType <> ListItemType.Item AndAlso
           e.Item.ItemType <> ListItemType.AlternatingItem Then Return

        Dim row As DataRowView = CType(e.Item.DataItem, DataRowView)
        Dim taskID As Integer = CInt(row("TaskID"))
        Dim formLink As String = If(IsDBNull(row("MicrosoftFormLink")), "", row("MicrosoftFormLink").ToString())
        Dim total As Integer = CInt(row("TotalAssignees"))
        Dim done As Integer = CInt(row("DoneAssignees"))

        CType(e.Item.FindControl("lblTaskIcon"), Label).Text = If(formLink = "", "📄 ", "🔗 ")
        CType(e.Item.FindControl("lblTaskName"), Label).Text = row("RequestedDocName").ToString()

        CType(e.Item.FindControl("lblDept"), Label).Text =
            If(IsDBNull(row("DeptName")), "-", row("DeptName").ToString())
        CType(e.Item.FindControl("lblProgram"), Label).Text =
            If(IsDBNull(row("ProgramName")), "-", row("ProgramName").ToString())
        CType(e.Item.FindControl("lblCategory"), Label).Text =
            If(IsDBNull(row("CategoryName")), "-", row("CategoryName").ToString())
        CType(e.Item.FindControl("lblCreatedBy"), Label).Text =
            If(IsDBNull(row("CreatedByName")), "-", row("CreatedByName").ToString())

        Dim isCompleted As Boolean = (total > 0 AndAlso done = total)
        Dim lblBadge As Label = CType(e.Item.FindControl("lblBadge"), Label)
        lblBadge.CssClass = If(isCompleted, "badge badge-done", "badge badge-progress")
        lblBadge.Text = If(isCompleted, "Completed", "In Progress")

        Dim lblDeadline As Label = CType(e.Item.FindControl("lblDeadline"), Label)
        Dim d As DateTime
        If DateTime.TryParse(row("Deadline").ToString(), d) Then
            Dim daysLeft As Integer = (d - DateTime.Today).Days
            If daysLeft > 0 Then
                lblDeadline.Text = d.ToString("MMM dd, yyyy") & " · " & daysLeft & " days left"
                lblDeadline.CssClass = "deadlineWarn"
            ElseIf daysLeft = 0 Then
                lblDeadline.Text = d.ToString("MMM dd, yyyy") & " · Today!"
                lblDeadline.CssClass = "deadlineWarn"
            Else
                lblDeadline.Text = d.ToString("MMM dd, yyyy") & " · Overdue"
                lblDeadline.CssClass = "deadlineOverdue"
            End If
        End If

        Dim percent As Integer = If(total > 0, CInt(Math.Round(done / total * 100)), 0)
        CType(e.Item.FindControl("lblProgress"), Label).Text = done & " of " & total & " done"
        Dim pnlFill As Panel = CType(e.Item.FindControl("pnlProgressFill"), Panel)
        pnlFill.Style("width") = percent & "%"
        pnlFill.Style("background") = If(percent = 100, "#2e7d32", "#0f70b7")
        CType(e.Item.FindControl("lblProgressLabel"), Label).Text = percent & "% completed"

        Dim map = TryCast(Session("AssigneesMap"), Dictionary(Of Integer, DataTable))
        Dim rptA As Repeater = CType(e.Item.FindControl("rptAssignees"), Repeater)
        rptA.DataSource = If(map IsNot Nothing AndAlso map.ContainsKey(taskID),
                             map(taskID), New DataTable())
        rptA.DataBind()
    End Sub

    ' ───────────────────────────────────────────────
    Protected Sub rptAssignees_ItemDataBound(sender As Object, e As RepeaterItemEventArgs)
        If e.Item.ItemType <> ListItemType.Item AndAlso
           e.Item.ItemType <> ListItemType.AlternatingItem Then Return

        Dim row As DataRowView = CType(e.Item.DataItem, DataRowView)
        Dim fullName As String = row("FullName").ToString()
        Dim canEdit As Boolean = Convert.ToBoolean(row("CanEdit"))
        Dim formLink As String = If(IsDBNull(row("FormLink")), "", row("FormLink").ToString())
        Dim status As String = row("Status").ToString()
        Dim docName As String = If(IsDBNull(row("UploadedDocName")), "", row("UploadedDocName").ToString())
        Dim lblAvatar As Label = CType(e.Item.FindControl("lblAvatar"), Label)
        lblAvatar.Style("background") = "#3F7CAC"
        Dim parts() As String = fullName.Trim().Split(" "c)
        Dim initials As String = ""
        If parts.Length >= 2 Then
            initials = parts(0)(0).ToString().ToUpper() & parts(1)(0).ToString().ToUpper()
        ElseIf parts.Length = 1 AndAlso parts(0).Length > 0 Then
            initials = parts(0)(0).ToString().ToUpper()
        End If
        lblAvatar.Text = initials
        CType(e.Item.FindControl("lblFullName"), Label).Text = fullName

        Dim lblType As Label = CType(e.Item.FindControl("lblTypeTag"), Label)
        If formLink <> "" Then
            lblType.CssClass = "typeTag type-link" : lblType.Text = "Link"
        ElseIf canEdit Then
            lblType.CssClass = "typeTag type-edit" : lblType.Text = "Edit"
        Else
            lblType.CssClass = "typeTag type-upload" : lblType.Text = "Upload"
        End If

        Dim lblFile As Literal = CType(e.Item.FindControl("lblFileStatus"), Literal)
        If formLink <> "" Then
            If status = "Done" Then
                lblFile.Text = "<a href='" & Server.HtmlEncode(formLink) & "' target='_blank' class='linkBtn'>🔗 Open Link</a>"
            Else
                lblFile.Text = "<span class='noFile'>Not reviewed yet</span>"
            End If
        ElseIf canEdit Then
            Dim targetDocID As String = If(IsDBNull(row("TargetDocumentID")), "", row("TargetDocumentID").ToString())
            Dim uploadedDocID As String = If(IsDBNull(row("UploadedDocID")), "", row("UploadedDocID").ToString())

            If status = "Done" Then
                ' لو في ملف مرفوع جديد استخدمه، لو لا استخدم التارجت
                Dim viewDocID As String = If(uploadedDocID <> "", uploadedDocID, targetDocID)
                Dim viewName As String = If(uploadedDocID <> "" AndAlso docName <> "", docName, "View Edited Doc")
                lblFile.Text = "<a href='DocView.aspx?docID=" & viewDocID & "' target='_blank' class='fileBtn'>📄 " & Server.HtmlEncode(viewName) & "</a>"
            Else
                lblFile.Text = "<span class='noFile'>Not edited yet</span>"
            End If
        Else
            If status = "Done" AndAlso docName <> "" Then
                lblFile.Text = "<a href='DocView.aspx?docID=" & row("UploadedDocID").ToString() & "' target='_blank' class='fileBtn'>📄 " & Server.HtmlEncode(docName) & "</a>"
            ElseIf status = "Done" Then
                lblFile.Text = "<span class='reviewed'>✅ Uploaded</span>"
            Else
                lblFile.Text = "<span class='noFile'>Not uploaded yet</span>"
            End If
        End If

        Dim lblSt As Label = CType(e.Item.FindControl("lblStatus"), Label)
        If status = "Done" Then
            lblSt.CssClass = "statusDone" : lblSt.Text = "✅ Done"
        Else
            lblSt.CssClass = "statusPend" : lblSt.Text = "⏳ Pending"
        End If

        ' Completed At
        Dim lblCompletedAt As Label = CType(e.Item.FindControl("lblCompletedAt"), Label)
        If status = "Done" AndAlso Not IsDBNull(row("CompletedAt")) Then
            lblCompletedAt.Text = Convert.ToDateTime(row("CompletedAt")).ToString("MMM dd, yyyy")

        Else
            lblCompletedAt.Text = "Not yet"

        End If
    End Sub

    ' ───────────────────────────────────────────────
    Protected Sub btnSearch_Click(sender As Object, e As EventArgs)
        Session("TrackPage") = 1
        Session("TrackSearch") = txtSearch.Text.Trim()
        LoadTasks(txtSearch.Text.Trim())
    End Sub

    Protected Sub btnPrev_Click(sender As Object, e As EventArgs)
        Session("TrackPage") = CInt(Session("TrackPage")) - 1
        LoadTasks(Session("TrackSearch").ToString())
    End Sub

    Protected Sub btnNext_Click(sender As Object, e As EventArgs)
        Session("TrackPage") = CInt(Session("TrackPage")) + 1
        LoadTasks(Session("TrackSearch").ToString())
    End Sub

End Class