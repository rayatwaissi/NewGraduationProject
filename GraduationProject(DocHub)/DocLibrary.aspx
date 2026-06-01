<%@ Page Title="Document Library" Language="vb" MasterPageFile="~/CommonBar.Master" AutoEventWireup="false" CodeBehind="DocLibrary.aspx.vb" Inherits="GraduationProject_DocHub_.DocLibrary" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
<style>
    .dept-tabs { display:flex; gap:6px; margin-bottom:14px; flex-wrap:wrap; }
    .dept-tab { padding:7px 18px; border-radius:20px; font-size:13px; font-weight:500; cursor:pointer; border:1.5px solid var(--gray-200); color:var(--gray-500); background:var(--white); transition:all 0.15s; }
    .dept-tab:hover { border-color:var(--blue-600); color:var(--blue-600); }
    .dept-tab.active { background:var(--blue-600); color:var(--white); border-color:var(--blue-600); }
    .search-wrap {
        background: var(--white);
        border-radius: var(--radius-lg);
        border: 1px solid var(--gray-200);
        box-shadow: var(--shadow-sm);
        padding: 24px;
        margin-bottom: 18px;
    }
    .search-input-row {
        display: flex;
        gap: 10px;
        margin-bottom: 16px;
    }
    .search-main-input {
        flex: 1;
        border: 1.5px solid var(--gray-200);
        border-radius: 10px;
        padding: 13px 18px;
        font-size: 16px;
        font-family: 'DM Sans', sans-serif;
        color: var(--gray-700);
        outline: none;
        transition: border-color .15s;
    }
    .search-main-input:focus { border-color: var(--blue-600); box-shadow: 0 0 0 3px rgba(37,99,235,.1); }
    .filters-row { display:flex; gap:8px; flex-wrap:wrap; align-items:center; }
    .filter-select {
        border: 1.5px solid var(--gray-200);
        border-radius: 8px;
        padding: 8px 12px;
        font-size: 13px;
        font-family: 'DM Sans', sans-serif;
        color: var(--gray-700);
        background: var(--white);
        outline: none;
        cursor: pointer;
        transition: border-color .15s;
    }
    .filter-select:focus { border-color: var(--blue-600); }
    .btn-clear { display:none; }
    .btn-clear.visible { display:inline-flex; }
    .table-wrap { overflow-x:auto; }
    table { width:100%; border-collapse:collapse; font-size:13.5px; }
    thead tr { background:var(--gray-50); border-bottom:1.5px solid var(--gray-200); }
    th { padding:10px 14px; text-align:left; font-weight:600; color:var(--gray-500); font-size:12px; text-transform:uppercase; letter-spacing:.04em; white-space:nowrap; }
    td { padding:12px 14px; border-bottom:1px solid var(--gray-100); vertical-align:middle; }
    tbody tr:hover { background:var(--gray-50); }
    tbody tr:last-child td { border-bottom:none; }
    .file-icon { width:32px; height:32px; border-radius:7px; display:flex; align-items:center; justify-content:center; font-size:16px; flex-shrink:0; }
    .file-icon.pdf   { background:#fee2e2; }
    .file-icon.word  { background:#dbeafe; }
    .file-icon.excel { background:#dcfce7; }
    .badge { display:inline-block; padding:2px 9px; border-radius:10px; font-size:11.5px; font-weight:600; }
    .badge-blue   { background:#dbeafe; color:#1e40af; }
    .badge-purple { background:#ede9fe; color:#6b21a8; }
    .badge-green  { background:#dcfce7; color:#15803d; }
    .badge-gray   { background:var(--gray-100); color:var(--gray-500); }
    .badge-public { background:#f0fdf4; color:#166534; border:1px solid #bbf7d0; }
    .btn { display:inline-flex; align-items:center; gap:5px; padding:7px 16px; border-radius:8px; font-size:13px; font-family:'DM Sans',sans-serif; font-weight:600; cursor:pointer; border:none; transition:all .15s; }
    .btn-primary { background:var(--blue-600); color:#fff; }
    .btn-primary:hover { background:var(--blue-700); }
    .btn-outline { background:var(--white); color:var(--gray-700); border:1.5px solid var(--gray-200); }
    .btn-outline:hover { border-color:var(--blue-600); color:var(--blue-600); }
    .btn-danger  { background:#fee2e2; color:#dc2626; border:1px solid #fecaca; }
    .btn-danger:hover { background:#fecaca; }
    .btn-ghost   { background:transparent; color:var(--gray-500); border:1.5px solid var(--gray-200); }
    .btn-ghost:hover { background:var(--gray-100); }
    .btn-sm { font-size:12.5px; padding:6px 14px; }
    .btn-upload { padding:11px 24px; font-size:14px; }
    .pagination { padding:14px 18px; border-top:1px solid var(--gray-100); display:flex; align-items:center; justify-content:space-between; }
    .page-info { font-size:13px; color:var(--gray-500); }
    .btn-page { padding:8px 16px; font-size:14px; font-weight:700; min-width:42px; }
    .version-select { font-size:12px; border:1px solid var(--gray-200); border-radius:5px; padding:2px 6px; background:var(--white); cursor:pointer; }
    .lock-badge { font-size:11px; color:var(--gray-400); background:var(--gray-100); padding:3px 7px; border-radius:6px; white-space:nowrap; }
    .actions-legend {
        display: flex;
        flex-direction: column;
        gap: 3px;
        margin-top: 8px;
    }
    .actions-legend span { font-size:10.5px; color:var(--gray-400); }
    .legend-bar { padding:10px 18px; background:var(--gray-50); border-top:1px solid var(--gray-100); display:flex; gap:16px; flex-wrap:wrap; }
    .legend-bar span { font-size:11.5px; color:var(--gray-500); }
    .version-select {
    font-size: 12px;
    border: 1px solid var(--gray-200);
    border-radius: 5px;
    padding: 2px 6px;
    background: var(--white);
    cursor: pointer;
}
</style>
</asp:Content>

<asp:Content ID="ContentPlaceHolder1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">

    <div class="topbar">
        <div class="topbar-title">Document Library</div>
    </div>

    <div class="content-area">

        <%-- SEARCH + FILTERS BOX --%>
        <div class="search-wrap">
            <div class="search-input-row">
                <asp:TextBox ID="txtSearch" runat="server"
                    CssClass="search-main-input"
                    placeholder="🔍 Search documents..." />
                <asp:Button ID="btnSearch" runat="server"
                    Text="Search"
                    CssClass="btn btn-primary"
                    OnClick="btnSearch_Click" />
            </div>

            <%-- Filters  --%>
            <div class="filters-row">

                <%-- Dept --%>
                <asp:DropDownList ID="ddlDept" runat="server" CssClass="filter-select" 
                    AutoPostBack="true" 
                    OnSelectedIndexChanged="ddlDept_SelectedIndexChanged">
                    <asp:ListItem Value="">All Departments</asp:ListItem>
                </asp:DropDownList>

                <%-- program --%>
                <asp:DropDownList ID="ddlProgram" runat="server" CssClass="filter-select">
                    <asp:ListItem Value="">All Programs</asp:ListItem>
                </asp:DropDownList>

                <%-- Category --%>
                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="filter-select">
                    <asp:ListItem Value="">All Categories</asp:ListItem>
                </asp:DropDownList>

                <%-- Year --%>
                <asp:DropDownList ID="ddlYear" runat="server" CssClass="filter-select">
                    <asp:ListItem Value="">All Years</asp:ListItem>
                </asp:DropDownList>

                <%-- Clear Filters --%>
                <asp:LinkButton ID="btnClear" runat="server"
                    CssClass="btn btn-ghost btn-sm btn-clear"
                    OnClick="btnClear_Click">✕ Clear Filters
                </asp:LinkButton>

            </div>
        </div>

        <%-- DOCUMENTS Library --%>
        <div class="card">
            <div class="card-header">
                <h3>All Documents
                    <span style="font-size:11.5px;font-weight:400;color:var(--gray-400);margin-left:4px;">
                        <asp:Label ID="lblTotalDocs" runat="server" Text="0" /> files
                    </span>
                </h3>
            </div>

            <div class="table-wrap">
                <table>
                    <thead>
                        <tr>
                            <th>Document</th>
                            <th>Department</th>
                            <th>Program</th>
                            <th>Category</th>
                            <th>Uploaded By</th>
                            <th>Date</th>
                            <th>Version</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="repDocuments" runat="server" 
                            OnItemCommand="repDocuments_ItemCommand"
                            OnItemDataBound="repDocuments_ItemDataBound">
                            <ItemTemplate>
                                <tr>
                                    <td>
                                        <a href='DocView.aspx?id=<%# Eval("DocID") %>'
                                           style="font-weight:700;color:var(--blue-800);text-decoration:none;cursor:pointer;">
                                            <%# Eval("DocName") %>
                                        </a>
                                    </td>                              
                                    <td>
                                        <span class="badge badge-blue">
                                            <%# Eval("Department") %>    
                                        </span>
                                    </td>
                                    <td style="font-size:12px;">
                                        <asp:Literal ID="litProgram" runat="server" 
                                            Text='<%# Eval("Program") %>' 
                                            Mode="PassThrough" />
                                    </td>
                                    <td><span class="badge badge-gray"><%# Eval("Category") %></span></td>
                                    <td><%# Eval("UploadedBy") %></td>
                                    <td style="font-size:12px;white-space:nowrap;"><%# Eval("UploadDate") %></td>
                                    <td>
                                        <asp:DropDownList ID="ddlVersion" runat="server" CssClass="version-select"
                                            DataTextField="VersionLabel"
                                            DataValueField="VersionID"
                                            onchange='window.location.href="DocView.aspx?id=<%# Eval("DocID") %>&versionID=" + this.value'>
                                        </asp:DropDownList>
                                    </td>   
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>
            </div>

            <%-- Pagination --%>
            <div class="pagination">
                <span class="page-info">
                    Showing <asp:Label ID="lblPageFrom" runat="server" Text="1" />–<asp:Label ID="lblPageTo" runat="server" Text="10" />
                    of <asp:Label ID="lblPageTotal" runat="server" Text="0" />
                </span>
                <div style="display:flex;gap:6px;">
                    <asp:LinkButton ID="btnPrev" runat="server" CssClass="btn btn-ghost btn-page" OnClick="btnPrev_Click">‹ Prev</asp:LinkButton>
                    <asp:LinkButton ID="btnNext" runat="server" CssClass="btn btn-primary btn-page" OnClick="btnNext_Click">Next ›</asp:LinkButton>
                </div>
            </div>
        </div>

    </div>

    <script>
        function checkFilters() {
            var department = document.getElementById('<%=ddlDept.ClientID%>').value;
        var program  = document.getElementById('<%= ddlProgram.ClientID %>').value;
        var category = document.getElementById('<%= ddlCategory.ClientID %>').value;
        var search   = document.getElementById('<%= txtSearch.ClientID %>').value;
        var clearBtn = document.getElementById('<%= btnClear.ClientID %>');

        if (program || category || search || department )
        {
            clearBtn.classList.add('visible');
        }
        else
        {
            clearBtn.classList.remove('visible');
        }
        }
        function updateDocLink(docID, versionID) {
            var link = document.getElementById('docLink_' + docID);
            if (link) {
                link.href = 'DocView.aspx?id=' + docID + '&versionID=' + versionID;
            }
        }
        document.addEventListener('DOMContentLoaded', function () {
            var selects = ['<%= ddlProgram.ClientID %>', '<%= ddlCategory.ClientID %>'];
                selects.forEach(function(id) {
                    var el = document.getElementById(id);
                    if (el) el.addEventListener('change', checkFilters);
                });
                var searchBox = document.getElementById('<%= txtSearch.ClientID %>');
            if (searchBox) searchBox.addEventListener('input', checkFilters);
            checkFilters();
        });
    </script>

</asp:Content>