Public Class WebForm1
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load

        If Not IsPostBack Then



        End If

    End Sub

    Protected Sub btnShowAddUser_Click(sender As Object, e As EventArgs)

        pnlAddUser.Visible = Not pnlAddUser.Visible

    End Sub

    Protected Sub btnAddUser_Click(sender As Object, e As EventArgs)

    End Sub

End Class
