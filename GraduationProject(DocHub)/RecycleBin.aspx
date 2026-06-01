<%@ Page Language="vb" 
         MasterPageFile="~/CommonBar.Master" 
         CodeBehind="RecycleBin.aspx.vb" 
         Inherits="GraduationProject_DocHub_.RecycleBin" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .page{display:block;min-height:100vh;}
        .app-layout{display:flex;min-height:calc(100vh - 48px);}
        .main-content{flex:1;background:var(--gray-50);overflow:auto;}
        .topbar{background:var(--white);border-bottom:1px solid var(--gray-200);padding:13px 26px;display:flex;align-items:center;justify-content:space-between;box-shadow:var(--shadow-sm);}
        .topbar-title{font-size:16px;font-weight:700;color:var(--blue-900);}
        .topbar-right{display:flex;align-items:center;gap:10px;}
        .btn{display:inline-flex;align-items:center;gap:5px;padding:7px 16px;border-radius:8px;font-size:13px;font-family:'DM Sans',sans-serif;font-weight:600;cursor:pointer;border:none;transition:all .15s;}
        .btn-success{background:#f0fdf4;border:1.5px solid #86efac;color:var(--success);}
        .btn-danger{background:#fef2f2;border:1.5px solid #fca5a5;color:var(--danger);}
        .btn-sm{padding:5px 11px;font-size:12px;}
        .content-area{padding:24px;}
        .alert{padding:10px 14px;border-radius:8px;font-size:13px;margin-bottom:14px;display:flex;align-items:flex-start;gap:8px;}
        .alert-warning{background:#fff7ed;border:1px solid #fed7aa;color:#c2410c;}
        .card{background:var(--white);border-radius:var(--radius-lg);box-shadow:var(--shadow-sm);border:1px solid var(--gray-200);overflow:hidden;}
        .card-header{padding:14px 18px;border-bottom:1px solid var(--gray-100);display:flex;align-items:center;justify-content:space-between;}
        .badge{display:inline-flex;align-items:center;padding:2px 9px;border-radius:16px;font-size:11px;font-weight:600;}
        .badge-blue{background:var(--blue-100);color:var(--blue-700);}
        .badge-green{background:#dcfce7;color:#15803d;}
        .badge-orange{background:#fff7ed;color:#c2410c;}
        .table-wrap{overflow-x:auto;}
        table{width:100%;border-collapse:collapse;font-size:13px;table-layout:fixed;}
        thead th{background:var(--gray-50);padding:10px 14px;text-align:left;font-size:11px;font-weight:700;color:var(--gray-500);text-transform:uppercase;letter-spacing:.5px;border-bottom:1px solid var(--gray-200);}
        tbody tr{border-bottom:1px solid var(--gray-100);transition:background .1s;}
        tbody tr:hover{background:var(--blue-50);}
        tbody td{padding:11px 14px;color:var(--gray-700);vertical-align:middle;}
        tbody tr:last-child{border-bottom:none;}
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
<div id="page-recycle" class="page">
  <div class="app-layout">
    <main class="main-content">

      <div class="topbar">
        <div class="topbar-title">Recycle Bin</div>
        <div class="topbar-right">
          <asp:Button ID="btnEmptyAll" runat="server"
            Text="Empty All"
            CssClass="btn btn-danger btn-sm"
            OnClick="btnEmptyAll_Click"
            OnClientClick="return confirm('Are you sure? All versions will be permanently deleted.');" />
        </div>
      </div>

      <div class="content-area">

        <div class="alert alert-warning">
          ⚠️ Deleted versions are kept for <strong>30 days</strong> before permanent removal.
          Restore anytime within this period.
        </div>

        <div class="card">
          <div class="card-header">
            <h3>
              Deleted Versions
              <asp:Label ID="lblCount" runat="server"
                style="font-size:11.5px;font-weight:400;color:var(--gray-400);margin-left:4px;" />
            </h3>
          </div>

          <div class="table-wrap">
            <table>
              <thead>
                <tr>
                  <th style="width:220px;">Document</th>
                  <th style="width:80px;">Version</th>
                  <th style="width:120px;">Department</th>
                  <th style="width:130px;">Deleted By</th>
                  <th style="width:110px;">Deleted On</th>
                  <th style="width:100px;">Expires In</th>
                  <th style="width:160px;">Actions</th>
                </tr>
              </thead>
              <tbody>
                <asp:Repeater ID="rptFiles" runat="server">
                  <ItemTemplate>
                    <tr>
                      <td>
                        <div style="font-weight:600;"><%# Eval("DocumentName") %></div>
                        <div style="font-size:11px;color:var(--gray-400);">
                          <%# Eval("FileType") %>
                        </div>
                      </td>
                      <td>v<%# Eval("VersionNumber") %></td>
                      <td><span class="badge badge-blue"><%# Eval("DepartmentName") %></span></td>
                      <td><%# Eval("DeletedByName") %></td>
                      <td><%# Eval("DeletedAt", "{0:MMM dd}") %></td>
                      <td>
                        <span class='<%# GetExpiryCssClass(Eval("ExpiresIn")) %>'>
                          <%# Eval("ExpiresIn") %> days
                        </span>
                      </td>
                      <td>
                        <div style="display:flex;gap:5px;">
                          <asp:LinkButton runat="server"
                            CommandName="RestoreVersion"
                            CommandArgument='<%# Eval("VersionID") %>'
                            CssClass="btn btn-success btn-sm"
                            OnClientClick="return confirm('Restore this version?');">
                            ↩ Restore
                          </asp:LinkButton>
                          <asp:LinkButton runat="server"
                            CommandName="DeleteVersion"
                            CommandArgument='<%# Eval("VersionID") %>'
                            CssClass="btn btn-danger btn-sm"
                            OnClientClick="return confirm('Permanently delete this version? This cannot be undone.');">
                            ✕ Delete
                          </asp:LinkButton>
                        </div>
                      </td>
                    </tr>
                  </ItemTemplate>
                </asp:Repeater>
              </tbody>
            </table>
          </div>
        </div>

      </div>
    </main>
  </div>
</div>
</asp:Content>