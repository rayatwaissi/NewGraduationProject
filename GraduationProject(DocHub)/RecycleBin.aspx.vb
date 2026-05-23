Public Class RecycleBin
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            Dim dt As New DataTable()
            dt.Columns.Add("DocumentID")
            dt.Columns.Add("Title")
            dt.Columns.Add("FileType")
            dt.Columns.Add("Version")
            dt.Columns.Add("DepartmentName")
            dt.Columns.Add("DeletedByName")
            dt.Columns.Add("DeletedOn")
            dt.Columns.Add("ExpiresIn")

            dt.Rows.Add(1, "Old Syllabus 2023", "PDF", "2", "BIT", "Dr. Ahmad", "2025-02-20", 8)
            dt.Rows.Add(2, "Project Report Q1", "DOCX", "1", "CS", "Dr. Sara", "2025-02-15", 15)
            dt.Rows.Add(3, "Lab Manual 2022", "PDF", "3", "IT", "Dr. Khalid", "2025-02-10", 25)

            rptFiles.DataSource = dt
            rptFiles.DataBind()

            lblCount.Text = dt.Rows.Count & " files"
        End If
    End Sub

    Protected Sub btnEmptyAll_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub gvFiles_RowCommand(sender As Object, e As GridViewCommandEventArgs)
    End Sub

    Public Function GetExpiryCssClass(expiresIn As Object) As String
        Dim days As Integer = Convert.ToInt32(expiresIn)
        If days <= 8 Then Return "badge badge-orange"
        Return "badge badge-green"
    End Function

End Class