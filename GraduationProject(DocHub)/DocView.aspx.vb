Public Class ViewDocument
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load

    End Sub

    Protected Sub btnDownload_Click(sender As Object, e As EventArgs)

    End Sub



    Protected Sub btnDelete_Click(sender As Object, e As EventArgs)

    End Sub

    Protected Sub btnShareWhatsApp_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub btnShareEmail_Click(sender As Object, e As EventArgs)
    End Sub

    Protected Sub repVersions_ItemCommand(source As Object, e As RepeaterCommandEventArgs)

    End Sub
    Protected Sub btnEdit_Click(sender As Object, e As EventArgs)
        Dim docId As String = Request.QueryString("DocID")  ' غير "id" إلى "DocID"
        If Not String.IsNullOrEmpty(docId) Then
            Response.Redirect("EditPage.aspx?DocID=" & docId)
        Else
            ' fallback لو الرابط بيستخدم "id"
            docId = Request.QueryString("id")
            If Not String.IsNullOrEmpty(docId) Then
                Response.Redirect("EditPage.aspx?DocID=" & docId)
            End If
        End If
    End Sub
End Class