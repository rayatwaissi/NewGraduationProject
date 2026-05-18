Public Class DocLibrary
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            Dim dt As New DataTable()
            dt.Columns.Add("DocID")
            dt.Columns.Add("DocName")
            dt.Columns.Add("Department")
            dt.Columns.Add("Program")
            dt.Columns.Add("Category")
            dt.Columns.Add("UploadedBy")
            dt.Columns.Add("UploadDate")
            dt.Columns.Add("AccessLevel")
            dt.Columns.Add("Versions")

            Dim row = dt.NewRow()
            row("DocID") = 1
            row("DocName") = "Syllabus BIT 2025"
            row("Department") = "BIT"
            row("Program") = "بكالوريوس IT"
            row("Category") = "Syllabus"
            row("UploadedBy") = "Dr. Raya"
            row("UploadDate") = "Jan 15, 2026"
            row("AccessLevel") = "Full Access"
            Dim versionsTable As New DataTable()
            versionsTable.Columns.Add("VersionID")
            versionsTable.Columns.Add("VersionLabel")
            Dim vRow = versionsTable.NewRow()
            vRow("VersionID") = 1
            vRow("VersionLabel") = "v1 ⭐"
            versionsTable.Rows.Add(vRow)
            row("Versions") = versionsTable
            dt.Rows.Add(row)

            repDocuments.DataSource = dt
            repDocuments.DataBind()

            lblTotalDocs.Text = "1"
        End If
    End Sub

    Protected Sub Filters_Changed(sender As Object, e As EventArgs)
    End Sub

    Protected Sub btnSearch_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub btnPrev_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub btnNext_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub btnClear_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub repDocuments_ItemCommand(source As Object, e As RepeaterCommandEventArgs)
    End Sub

    Public Function GetDeptBadgeClass(dept As String) As String
        Return "badge badge-gray"
    End Function

End Class