<%@ Page Title="DocView" Language="vb" MasterPageFile="~/CommonBar.Master" AutoEventWireup="false" CodeBehind="DocView.aspx.vb"
Inherits="GraduationProject_DocHub_.DocView" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="HeadContent" runat="server">
<style>
    .breadcrumb { display:flex; align-items:center; gap:6px; font-size:13px; color:var(--gray-400); margin-bottom:16px; }
    .breadcrumb a { color:var(--blue-600); cursor:pointer; text-decoration:none; }
    .breadcrumb a:hover { text-decoration:underline; }
    .breadcrumb span { color:var(--gray-400); }
    .doc-layout { display:grid; grid-template-columns:1fr 300px; gap:16px; align-items:start; }
    .preview-toolbar { background:var(--gray-50); border-bottom:1px solid var(--gray-200); padding:10px 16px; display:flex; align-items:center; justify-content:space-between; border-radius:var(--radius-lg) var(--radius-lg) 0 0; }
    .preview-filename { display:flex; align-items:center; gap:8px; font-size:13px; font-weight:600; color:var(--gray-700); }
    .preview-frame { width:100%; height:580px; border:none; background:#fff; }
    .meta-row { display:flex; justify-content:space-between; align-items:center; padding:8px 0; border-bottom:1px solid var(--gray-100); font-size:13px; }
    .meta-row:last-child { border-bottom:none; }
    .meta-label { color:var(--gray-400); }
    .meta-value { font-weight:500; text-align:right; }
    .version-item { display:flex; align-items:center; gap:10px; padding:10px 16px; border-bottom:1px solid var(--gray-100); }
    .version-item:last-child { border-bottom:none; }
    .version-badge { background:var(--gray-100); color:var(--gray-600); font-size:11.5px; font-weight:700; padding:3px 9px; border-radius:8px; white-space:nowrap; }
    .version-badge.current { background:#dbeafe; color:#1e40af; }
    .version-info { flex:1; }
    .version-info .v-title { font-size:12.5px; font-weight:600; color:var(--gray-700); }
    .version-info .v-meta  { font-size:11.5px; color:var(--gray-400); margin-top:2px; }
    .btn { display:inline-flex; align-items:center; gap:5px; padding:7px 16px; border-radius:8px; font-size:13px; font-family:'DM Sans',sans-serif; font-weight:600; cursor:pointer; border:none; transition:all .15s; }
    .btn-primary { background:var(--blue-600); color:#fff; }
    .btn-primary:hover { background:var(--blue-700); }
    .btn-outline { background:var(--white); color:var(--gray-700); border:1.5px solid var(--gray-200); }
    .btn-outline:hover { border-color:var(--blue-600); color:var(--blue-600); }
    .btn-ghost { background:transparent; color:var(--gray-500); border:1.5px solid var(--gray-200); }
    .btn-ghost:hover { background:var(--gray-100); }
    .btn-danger { background:#fee2e2; color:#dc2626; border:1px solid #fecaca; }
    .btn-danger:hover { background:#fecaca; }
    .btn-sm { font-size:12.5px; padding:6px 14px; }

    .badge { display:inline-block; padding:2px 9px; border-radius:10px; font-size:11.5px; font-weight:600; }
    .badge-blue   { background:#dbeafe; color:#1e40af; }
    .badge-purple { background:#ede9fe; color:#6b21a8; }
    .badge-green  { background:#dcfce7; color:#15803d; }
    .badge-gray   { background:var(--gray-100); color:var(--gray-500); }

    @media (max-width: 900px) {
        .doc-layout { grid-template-columns: 1fr; }
    }
</style>
</asp:Content>

<asp:Content ID="ContentPlaceHolder1" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
<asp:HiddenField ID="hfCurrentVersionID" runat="server" />
    <script>
        function printDoc() {
            var frame = document.getElementById('<%= docFrame.ClientID %>');
            if (!frame || !frame.src || frame.src === '') {
                alert('No document to print.');
                return;
            }
            frame.contentWindow.focus();
            frame.contentWindow.print();
        }

        function toggleShare() {
            var d = document.getElementById('shareDropdown');
            d.style.display = d.style.display === 'none' ? 'block' : 'none';
        }

        function switchPreview(filePath, versionID) {
            var frame = document.getElementById('<%= docFrame.ClientID %>');
                if (frame) {
                    frame.src = filePath;
                }
                document.getElementById('<%= hfCurrentFilePath.ClientID %>').value = filePath;
                document.getElementById('<%= hfCurrentVersionID.ClientID %>').value = versionID;
        }

        document.addEventListener('click', function (e) {
            var dropdown = document.getElementById('shareDropdown');
            if (!e.target.closest('#shareDropdown') && !e.target.closest('button')) {
                dropdown.style.display = 'none';
            }
        });
    </script>

    <div class="topbar">
        <div class="topbar-title">View Document</div>
        <div class="topbar-right" style="display:flex;gap:8px;flex-wrap:wrap;">

            <%-- Print — only shown for PDF files (controlled from backend) --%>
            <asp:Panel ID="pnlPrint" runat="server">
                <button type="button" class="btn btn-outline btn-sm" onclick="printDoc();">&#128424; Print</button>
            </asp:Panel>

            <%-- Download — shown based on access level --%>
            <asp:LinkButton ID="btnDownload" runat="server" CssClass="btn btn-outline btn-sm"
                OnClick="btnDownload_Click">&#11015; Download
            </asp:LinkButton>

            <%-- Edit — shown for uploader or users with Edit/Full Access --%>
            <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline btn-sm"
                OnClick="btnEdit_Click">&#9999; Edit
            </asp:LinkButton>

            <%-- Delete — shown based on role rules --%>
            <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-danger btn-sm"
                OnClick="btnDelete_Click"
                OnClientClick="return confirm('Are you sure you want to delete this document?');">&#128465; Delete
            </asp:LinkButton>

            <%-- Share Dropdown --%>
            <asp:Panel ID="pnlShare" runat="server">
                <div style="position:relative;display:inline-block;">
                    <button class="btn btn-outline btn-sm" onclick="toggleShare(); return false;">&#128228; Share &#9660;</button>
                    <div id="shareDropdown" style="display:none;position:absolute;right:0;top:110%;background:white;border:1.5px solid var(--gray-200);border-radius:10px;box-shadow:var(--shadow-sm);min-width:200px;z-index:100;overflow:hidden;">

                        <asp:LinkButton ID="btnEmail" runat="server"
                            OnClick="btnShareEmail_Click"
                            style="display:flex;align-items:center;gap:8px;padding:11px 16px;width:100%;background:#eff6ff;color:#1d4ed8;font-weight:600;font-size:13px;border:none;cursor:pointer;text-decoration:none;">
                            &#128231; Share via Email
                        </asp:LinkButton>

                    </div>
                </div>
            </asp:Panel>

        </div>
    </div>

    <asp:HiddenField ID="hfCurrentFilePath" runat="server" />
    <div class="content-area">

        <%-- Breadcrumb --%>
        <div class="breadcrumb">
            <asp:HyperLink ID="lnkLibrary" runat="server" NavigateUrl="~/DocLibrary.aspx">Document Library</asp:HyperLink>
            <span>/</span>
            <asp:Label ID="lblBreadDept" runat="server" />
            <span>/</span>
            <asp:Label ID="lblBreadName" runat="server" />
        </div>

        <div class="doc-layout">

            <%-- Document Preview --%>
            <div>
                <div class="card" style="overflow:hidden;">
                    <div class="preview-toolbar">
                        <div class="preview-filename">
                            <asp:Label ID="lblFileName" runat="server" style="font-size:13px;font-weight:600;" />
                            <asp:Label ID="lblFileType" runat="server" CssClass="badge badge-gray" />
                        </div>
                    </div>
                    <iframe id="docFrame" runat="server" class="preview-frame" allowfullscreen="true"></iframe>
                    <asp:Panel ID="pnlNoPreview" runat="server" Visible="false"
                        style="height:300px;display:flex;align-items:center;justify-content:center;flex-direction:column;gap:12px;color:var(--gray-400);">
                        <div style="font-size:40px;">📄</div>
                        <div style="font-size:14px;font-weight:600;">Preview not available for this file type</div>
                        <div style="font-size:12px;">Please download the file to view it</div>
                    </asp:Panel>
                </div>
            </div>

            <%-- Right Panel --%>
            <div style="display:flex;flex-direction:column;gap:14px;">

                <%-- Document Info --%>
                <div class="card">
                    <div class="card-header"><h3>Document Info</h3></div>
                    <div style="padding:12px 16px;">
                        <div class="meta-row">
                            <span class="meta-label">Name</span>
                            <asp:Label ID="lblDocName" runat="server" CssClass="meta-value" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Department</span>
                            <asp:Label ID="lblDept" runat="server" CssClass="badge badge-blue" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Program</span>
                            <asp:Literal ID="lblProgram" runat="server" Mode="PassThrough" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Category</span>
                            <asp:Label ID="lblCategory" runat="server" CssClass="badge badge-gray" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Academic Year</span>
                            <asp:Label ID="lblYear" runat="server" CssClass="meta-value" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Uploaded By</span>
                            <asp:Label ID="lblUploadedBy" runat="server" CssClass="meta-value" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Upload Date</span>
                            <asp:Label ID="lblUploadDate" runat="server" CssClass="meta-value" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Last Edit</span>
                            <asp:Label ID="lblLastEdit" runat="server" CssClass="meta-value" />
                        </div>
                        <div class="meta-row">
                            <span class="meta-label">Access</span>
                            <asp:Label ID="lblAccess" runat="server" CssClass="badge badge-blue" />
                        </div>
                    </div>
                </div>

                <%-- Versions --%>
                <div class="card">
                    <div class="card-header"><h3>Versions</h3></div>
                    <asp:Repeater ID="repVersions" runat="server" OnItemCommand="repVersions_ItemCommand">
                        <ItemTemplate>
                                <div class="version-item" style="cursor:pointer;"
                                    onclick="switchPreview('<%# ResolveUrl(Eval("FilePath").ToString()) %>', '<%# Eval("VersionID") %>')">
                                    <div class='version-badge <%# If(CBool(Eval("IsLatest")), "current", "") %>'>                                    v<%# Eval("VersionNumber") %> <%# If(CBool(Eval("IsLatest")), "&#11088;", "") %>
                                </div>
                                <div class="version-info">
                                    <div class="v-title"><%# If(CBool(Eval("IsLatest")), "Current — ", "") %><%# CDate(Eval("UploadDate")).ToString("MMM dd") %></div>
                                    <div class="v-meta"><%# Eval("UploadedBy") %> · <%# Eval("Notes") %></div>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>

            </div>
        </div>
    </div>

</asp:Content>
