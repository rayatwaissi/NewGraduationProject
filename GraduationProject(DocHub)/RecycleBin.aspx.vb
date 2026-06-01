Imports System.Data
Imports System.Data.SqlClient
Imports System.Configuration

Public Class RecycleBin
    Inherits System.Web.UI.Page

    Private ReadOnly ConnStr As String = ConfigurationManager.ConnectionStrings("DocHubDB").ConnectionString

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If Not IsPostBack Then
            PermanentlyDeleteExpired()
            LoadDeletedVersions()
        End If
    End Sub

    ' ── تحذف الفيرجن اللي فات عليها 30 يوم ──
    Private Sub PermanentlyDeleteExpired()
        Using conn As New SqlConnection(ConnStr)
            conn.Open()

            ' اجيب IDs الفيرجن المنتهية
            Dim expiredVersions As New List(Of Integer)
            Dim selectCmd As New SqlCommand(
                "SELECT VersionID, DocumentID FROM Document_Versions 
                 WHERE IsDeleted = 1 AND DATEDIFF(DAY, DeletedAt, GETDATE()) > 30", conn)

            Dim reader = selectCmd.ExecuteReader()
            Dim expiredWithDocs As New List(Of (Integer, Integer)) ' (VersionID, DocumentID)
            While reader.Read()
                expiredWithDocs.Add((reader.GetInt32(0), reader.GetInt32(1)))
            End While
            reader.Close()

            For Each pair In expiredWithDocs
                Dim versionID = pair.Item1
                Dim documentID = pair.Item2
                Dim markCmd As New SqlCommand(
    "UPDATE Task_Assignees SET WasDeleted = 1, VersionID = NULL 
     WHERE VersionID = @VersionID", conn)
                markCmd.Parameters.AddWithValue("@VersionID", versionID)
                markCmd.ExecuteNonQuery()
                ' احذف الفيرجن
                Dim delCmd As New SqlCommand(
                    "DELETE FROM Document_Versions WHERE VersionID = @VersionID", conn)
                delCmd.Parameters.AddWithValue("@VersionID", versionID)
                delCmd.ExecuteNonQuery()

                ' تحقق إذا ما ضل فيرجن للدوكيمنت هاد
                UpdateDocumentAfterVersionChange(documentID, conn)
            Next
        End Using
    End Sub

    Private Function GetCurrentUserID() As Integer
        Return Convert.ToInt32(Session("UserID"))
    End Function

    Private Function GetCurrentUserRoleID() As Integer
        Return Convert.ToInt32(Session("RoleID"))
    End Function

    Private Function GetCurrentUserDeptID() As Integer
        If Session("DeptID") IsNot Nothing AndAlso Session("DeptID").ToString() <> "" Then
            Return Convert.ToInt32(Session("DeptID"))
        End If
        Return 0
    End Function

    ' ── تحدث CurrentVersion أو تحذف الدوكيمنت إذا ما ضل فيرجن ──
    Private Sub UpdateDocumentAfterVersionChange(ByVal documentID As Integer, ByVal conn As SqlConnection)
        ' اجيب آخر فيرجن غير محذوفة
        Dim checkCmd As New SqlCommand(
            "SELECT MAX(VersionNumber) FROM Document_Versions 
             WHERE DocumentID = @DocID AND IsDeleted = 0
             AND IsFileVersion = 1", conn)
        checkCmd.Parameters.AddWithValue("@DocID", documentID)
        Dim maxVersion = checkCmd.ExecuteScalar()

        If maxVersion Is DBNull.Value OrElse maxVersion Is Nothing Then
            ' ما ضل فيرجن = احذف الدوكيمنت والجداول المرتبطة
            Dim tables() As String = {"Document_Access", "Document_Programs"}
            For Each tbl As String In tables
                Dim delRel As New SqlCommand(
                    "DELETE FROM " & tbl & " WHERE DocumentID = @DocID", conn)
                delRel.Parameters.AddWithValue("@DocID", documentID)
                delRel.ExecuteNonQuery()
            Next

            Dim nullifyCmd As New SqlCommand(
    "UPDATE Task_Assignees SET WasDeleted = 1, UploadedDocID = NULL
     WHERE UploadedDocID = @DocID OR TargetDocumentID = @DocID", conn)
            nullifyCmd.Parameters.AddWithValue("@DocID", documentID)
            nullifyCmd.ExecuteNonQuery()

            Dim delDoc As New SqlCommand(
                "DELETE FROM Documents WHERE DocumentID = @DocID", conn)
            delDoc.Parameters.AddWithValue("@DocID", documentID)
            delDoc.ExecuteNonQuery()
        Else
            ' حدث CurrentVersion لآخر فيرجن موجودة
            Dim updateCmd As New SqlCommand(
                "UPDATE Documents SET CurrentVersion = @Version WHERE DocumentID = @DocID", conn)
            updateCmd.Parameters.AddWithValue("@Version", CInt(maxVersion))
            updateCmd.Parameters.AddWithValue("@DocID", documentID)
            updateCmd.ExecuteNonQuery()
        End If
    End Sub

    ' tasnim
    Private Sub LoadDeletedVersions()
        Dim roleID As Integer = GetCurrentUserRoleID()
        Dim userID As Integer = GetCurrentUserID()
        Dim deptID As Integer = GetCurrentUserDeptID()

        Dim sql As String = "
        SELECT 
            MAX(dv.VersionID) AS VersionID,
            dv.DocumentID,
            dv.VersionNumber,
            d.DocumentName,
            d.FileType,
            MAX(dept.DeptName) AS DepartmentName,
            MAX(u.FullName) AS DeletedByName,
            MAX(dv.DeletedAt) AS DeletedAt,
            30 - DATEDIFF(DAY, MAX(dv.DeletedAt), GETDATE()) AS ExpiresIn
        FROM Document_Versions dv
        INNER JOIN Documents d ON d.DocumentID = dv.DocumentID
        LEFT JOIN Users uploader ON uploader.UserID = d.UploadedBy
        LEFT JOIN Departments dept ON dept.DeptID = uploader.DeptID
        LEFT JOIN Users u ON u.UserID = dv.DeletedBy
        WHERE dv.IsDeleted = 1
        AND dv.IsFileVersion = 1"

        If roleID = 5 Then
            sql &= " AND (d.UploadedBy = " & userID &
               " OR d.DocumentID IN (SELECT DocumentID FROM Document_Access WHERE UserID = " & userID & "))"
        ElseIf roleID = 6 Then
            sql &= " AND (uploader.DeptID = " & deptID &
               " OR d.DocumentID IN (SELECT DocumentID FROM Document_Access WHERE UserID = " & userID & "))"
        ElseIf roleID = 7 Then
            sql &= " AND (d.UploadedBy = " & userID &
               " OR d.DocumentID IN (SELECT DocumentID FROM Document_Access WHERE UserID = " & userID & "))"
        End If

        sql &= " GROUP BY dv.DocumentID, dv.VersionNumber, d.DocumentName, d.FileType"
        sql &= " ORDER BY MAX(dv.DeletedAt) DESC"

        Using conn As New SqlConnection(ConnStr)
            Dim cmd As New SqlCommand(sql, conn)
            Dim da As New SqlDataAdapter(cmd)
            Dim dt As New DataTable()
            da.Fill(dt)
            rptFiles.DataSource = dt
            rptFiles.DataBind()
            lblCount.Text = "(" & dt.Rows.Count & " versions)"
        End Using
    End Sub

    Protected Sub rptFiles_ItemCommand(ByVal source As Object, ByVal e As RepeaterCommandEventArgs) Handles rptFiles.ItemCommand
        Dim versionID As Integer = Convert.ToInt32(e.CommandArgument)

        If e.CommandName = "RestoreVersion" Then
            RestoreVersion(versionID)
        ElseIf e.CommandName = "DeleteVersion" Then
            PermanentlyDeleteVersion(versionID)
        End If

        LoadDeletedVersions()
    End Sub

    'tasnim
    Private Sub RestoreVersion(ByVal versionID As Integer)
        Using conn As New SqlConnection(ConnStr)
            conn.Open()

            ' Get DocumentID and VersionNumber
            Dim getDoc As New SqlCommand(
            "SELECT DocumentID, VersionNumber FROM Document_Versions WHERE VersionID = @VersionID", conn)
            getDoc.Parameters.AddWithValue("@VersionID", versionID)
            Dim reader = getDoc.ExecuteReader()
            Dim documentID As Integer = 0
            Dim versionNumber As Integer = 0
            If reader.Read() Then
                documentID = reader.GetInt32(0)
                versionNumber = reader.GetInt32(1)
            End If
            reader.Close()

            ' Restore ALL rows with same VersionNumber (file + metadata updates)
            Dim restoreCmd As New SqlCommand("
            UPDATE Document_Versions 
            SET IsDeleted = 0, DeletedAt = NULL, DeletedBy = NULL 
            WHERE DocumentID = @DocID AND VersionNumber = @VersionNumber", conn)
            restoreCmd.Parameters.AddWithValue("@DocID", documentID)
            restoreCmd.Parameters.AddWithValue("@VersionNumber", versionNumber)
            restoreCmd.ExecuteNonQuery()

            ' Restore the document itself
            Dim restoreDocCmd As New SqlCommand("
            UPDATE Documents 
            SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL
            WHERE DocumentID = @DocID", conn)
            restoreDocCmd.Parameters.AddWithValue("@DocID", documentID)
            restoreDocCmd.ExecuteNonQuery()

            ' Update CurrentVersion if restored version is newer
            Dim updateCmd As New SqlCommand("
            UPDATE Documents 
            SET CurrentVersion = CASE WHEN @Version > CurrentVersion THEN @Version ELSE CurrentVersion END
            WHERE DocumentID = @DocID", conn)
            updateCmd.Parameters.AddWithValue("@Version", versionNumber)
            updateCmd.Parameters.AddWithValue("@DocID", documentID)
            updateCmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub PermanentlyDeleteVersion(ByVal versionID As Integer)
        Using conn As New SqlConnection(ConnStr)
            conn.Open()

            ' Get DocumentID and VersionNumber
            Dim getDoc As New SqlCommand(
            "SELECT DocumentID, VersionNumber FROM Document_Versions WHERE VersionID = @VersionID", conn)
            getDoc.Parameters.AddWithValue("@VersionID", versionID)
            Dim reader = getDoc.ExecuteReader()
            Dim documentID As Integer = 0
            Dim versionNumber As Integer = 0
            If reader.Read() Then
                documentID = reader.GetInt32(0)
                versionNumber = reader.GetInt32(1)
            End If
            reader.Close()

            ' Nullify Task_Assignees for all rows with this VersionNumber
            Dim nullifyCmd As New SqlCommand("
            UPDATE Task_Assignees SET WasDeleted = 1
            WHERE VersionID IN (
                SELECT VersionID FROM Document_Versions 
                WHERE DocumentID = @DocID AND VersionNumber = @VersionNumber
            )", conn)
            nullifyCmd.Parameters.AddWithValue("@DocID", documentID)
            nullifyCmd.Parameters.AddWithValue("@VersionNumber", versionNumber)
            nullifyCmd.ExecuteNonQuery()

            ' Permanently delete ALL rows with this VersionNumber
            Dim delCmd As New SqlCommand("
            DELETE FROM Document_Versions 
            WHERE DocumentID = @DocID AND VersionNumber = @VersionNumber", conn)
            delCmd.Parameters.AddWithValue("@DocID", documentID)
            delCmd.Parameters.AddWithValue("@VersionNumber", versionNumber)
            delCmd.ExecuteNonQuery()

            ' Update document or delete if no versions remain
            UpdateDocumentAfterVersionChange(documentID, conn)
        End Using
    End Sub

    Protected Sub btnEmptyAll_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnEmptyAll.Click
        Dim roleID As Integer = GetCurrentUserRoleID()
        Dim userID As Integer = GetCurrentUserID()
        Dim deptID As Integer = GetCurrentUserDeptID()

        Dim sql As String = "
            SELECT dv.VersionID, dv.DocumentID 
            FROM Document_Versions dv
            INNER JOIN Documents d ON d.DocumentID = dv.DocumentID
            LEFT JOIN Users uploader ON uploader.UserID = d.UploadedBy
            WHERE dv.IsDeleted = 1
            AND dv.IsFileVersion = 1"

        If roleID = 5 Then
            sql &= " AND (d.UploadedBy = " & userID &
                   " OR d.DocumentID IN (SELECT DocumentID FROM Document_Access WHERE UserID = " & userID & "))"
        ElseIf roleID = 6 Then
            sql &= " AND (uploader.DeptID = " & deptID &
                   " OR d.DocumentID IN (SELECT DocumentID FROM Document_Access WHERE UserID = " & userID & "))"
        ElseIf roleID = 7 Then
            sql &= " AND (d.UploadedBy = " & userID &
                   " OR d.DocumentID IN (SELECT DocumentID FROM Document_Access WHERE UserID = " & userID & "))"
        End If

        Dim pairs As New List(Of (Integer, Integer))

        Using conn As New SqlConnection(ConnStr)
            conn.Open()

            Dim cmd As New SqlCommand(sql, conn)
            Dim reader = cmd.ExecuteReader()
            While reader.Read()
                pairs.Add((reader.GetInt32(0), reader.GetInt32(1)))
            End While
            reader.Close()

            ' اجمع الـ DocumentIDs المتأثرة
            Dim affectedDocs As New HashSet(Of Integer)

            For Each pair In pairs
                ' صفّر الـ VersionID أولاً
                Dim nullCmd As New SqlCommand(
    "UPDATE Task_Assignees SET WasDeleted = 1
     WHERE VersionID = @VersionID", conn)
                nullCmd.Parameters.AddWithValue("@VersionID", pair.Item1)
                nullCmd.ExecuteNonQuery()
                Dim delCmd As New SqlCommand(
        "DELETE FROM Document_Versions WHERE VersionID = @VersionID", conn)
                delCmd.Parameters.AddWithValue("@VersionID", pair.Item1)
                delCmd.ExecuteNonQuery()
                affectedDocs.Add(pair.Item2)
            Next
        End Using

        LoadDeletedVersions()
    End Sub

    Public Function GetExpiryCssClass(ByVal expiresIn As Object) As String
        If expiresIn Is DBNull.Value OrElse expiresIn Is Nothing Then
            Return "badge badge-orange"
        End If
        Dim days As Integer = Convert.ToInt32(expiresIn)
        If days <= 5 Then
            Return "badge badge-orange"
        ElseIf days <= 15 Then
            Return "badge badge-blue"
        Else
            Return "badge badge-green"
        End If
    End Function

End Class