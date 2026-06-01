<%@ Page Language="vb"
    MasterPageFile="~/CommonBar.Master"
    CodeBehind="Dashboard.aspx.vb"
    Inherits="GraduationProject_DocHub_.Dashboard"
%>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
<link href="https://fonts.googleapis.com/css2?family=DM+Sans:wght@300;400;500;600;700&display=swap" rel="stylesheet"/>
<style>
:root {
    --blue-900:#0a2342; --blue-800:#1a3a5c; --blue-700:#1e4d8c;
    --blue-600:#1f6fb2; --blue-500:#2589d6; --blue-400:#4da6e8;
    --blue-100:#e8f4fd; --blue-50:#f0f8ff;
    --white:#ffffff;
    --gray-50:#f8fafc; --gray-100:#f1f5f9; --gray-200:#e2e8f0;
    --gray-300:#cbd5e1; --gray-400:#94a3b8; --gray-500:#64748b;
    --gray-700:#334155; --gray-900:#0f172a;
    --success:#16a34a; --warning:#d97706; --danger:#dc2626;
    --radius:10px; --radius-lg:14px;
    --shadow-sm:0 1px 3px rgba(0,0,0,0.07);
    --shadow-md:0 4px 16px rgba(10,35,66,0.10);
}

* { box-sizing:border-box; margin:0; padding:0; }
body { font-family:'DM Sans',sans-serif; background:#eef2f7; color:var(--gray-900); }

.dash { padding:28px; }

/* Welcome banner */
.welcome-banner {
    background: linear-gradient(120deg, var(--blue-900) 0%, var(--blue-600) 100%);
    border-radius:var(--radius-lg);
    padding:24px 28px;
    margin-bottom:24px;
    display:flex;
    align-items:center;
    justify-content:space-between;
    color:#fff;
}
.welcome-label {
    font-size:11px;
    opacity:0.55;
    text-transform:uppercase;
    letter-spacing:1px;
    margin-bottom:5px;
}
.welcome-name { font-size:22px; font-weight:700; letter-spacing:-0.3px; }
.welcome-icon {
    width:48px; height:48px;
    background:rgba(255,255,255,0.12);
    border-radius:12px;
    display:flex; align-items:center; justify-content:center;
    font-size:22px;
}

/* Stat cards */
.stats-grid {
    display:grid;
    grid-template-columns:repeat(auto-fit, minmax(200px, 1fr));
    gap:16px;
    margin-bottom:24px;
}
.stat-card {
    background:var(--white);
    border-radius:var(--radius-lg);
    padding:20px;
    border:1px solid var(--gray-200);
    box-shadow:var(--shadow-sm);
    display:flex;
    align-items:center;
    gap:16px;
}
.stat-icon-wrap {
    width:46px; height:46px;
    border-radius:12px;
    display:flex; align-items:center; justify-content:center;
    font-size:20px;
    flex-shrink:0;
}
.stat-icon-wrap.blue  { background:#dbeafe; }
.stat-icon-wrap.green { background:#dcfce7; }
.stat-icon-wrap.orange{ background:#ffedd5; }
.stat-icon-wrap.purple{ background:#ede9fe; }
.stat-value { font-size:26px; font-weight:700; color:var(--blue-900); line-height:1; }
.stat-label { font-size:12px; color:var(--gray-500); margin-top:3px; }

/* Cards */
.card {
    background:var(--white);
    border-radius:var(--radius-lg);
    border:1px solid var(--gray-200);
    box-shadow:var(--shadow-sm);
    overflow:hidden;
    margin-bottom:24px;
}
.card-header {
    padding:16px 20px;
    border-bottom:1px solid var(--gray-100);
    display:flex; align-items:center; justify-content:space-between;
}
.card-title { font-size:15px; font-weight:600; color:var(--gray-900); }

/* Table */
.table-wrap { overflow-x:auto; }
table { width:100%; border-collapse:collapse; font-size:13px; }
thead th {
    background:var(--gray-50);
    padding:11px 18px;
    text-align:left;
    font-size:11px;
    font-weight:700;
    color:var(--gray-400);
    text-transform:uppercase;
    letter-spacing:.6px;
    border-bottom:1px solid var(--gray-200);
}
tbody tr { border-bottom:1px solid var(--gray-100); transition:background .12s; }
tbody tr:hover { background:var(--blue-50); }
tbody tr:last-child { border-bottom:none; }
tbody td { padding:13px 18px; color:var(--gray-700); vertical-align:middle; }

/* Dept name pill */
.dept-name {
    display:inline-flex; align-items:center; gap:6px;
    font-weight:600; font-size:13px; color:var(--blue-900);
}
.dept-dot {
    width:7px; height:7px; border-radius:50%;
    background:var(--blue-500); flex-shrink:0;
}

/* Badge */
.badge {
    display:inline-flex; align-items:center;
    padding:3px 10px; border-radius:20px;
    font-size:11px; font-weight:600;
}
.badge-orange { background:#fff7ed; color:#c2410c; }
.badge-blue   { background:var(--blue-100); color:var(--blue-700); }
.badge-gray   { background:var(--gray-100); color:var(--gray-500); }

/* Bottom grid */
.bottom-grid { display:grid; grid-template-columns:1fr 1fr; gap:20px; }

/* Notification items */
.notif-item {
    display:flex; gap:12px;
    padding:14px 18px;
    border-bottom:1px solid var(--gray-100);
    align-items:flex-start;
}
.notif-item:last-child { border-bottom:none; }
.notif-item.unread { background:#f0f8ff; }
.notif-dot {
    width:8px; height:8px; border-radius:50%;
    background:var(--blue-500); flex-shrink:0; margin-top:4px;
}
.notif-dot.read { background:var(--gray-200); }
.notif-text { font-size:13px; color:var(--gray-700); line-height:1.5; }
.notif-time { font-size:11px; color:var(--gray-400); margin-top:3px; }

/* View all btn */
.btn-outline {
    display:inline-flex; align-items:center; gap:5px;
    padding:6px 14px; border-radius:8px;
    font-size:12px; font-weight:600; font-family:'DM Sans',sans-serif;
    background:transparent;
    border:1.5px solid var(--blue-600);
    color:var(--blue-600);
    cursor:pointer; transition:all .15s;
}
.btn-outline:hover { background:var(--blue-50); }

/* Empty state */
.empty-state {
    padding:40px 20px;
    text-align:center;
    color:var(--gray-400);
    font-size:13px;
}
.empty-state i { font-size:32px; display:block; margin-bottom:8px; opacity:0.4; }
</style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
<div class="dash">

    <!-- Welcome -->
    <div class="welcome-banner">
        <div>
            <div class="welcome-label">Welcome back</div>
            <asp:Label ID="lblUserName" runat="server" CssClass="welcome-name" Text="" />
        </div>
    </div>

    <!-- Stats -->
    <div class="stats-grid">

        <asp:Panel ID="pnlStatDept" runat="server">
        <div class="stat-card">
            <div class="stat-icon-wrap blue">&#127963;</div>
            <div>
                <asp:Label ID="lblDeptNum" runat="server" CssClass="stat-value" Text="0"/>
                <div class="stat-label">Departments</div>
            </div>
        </div>
        </asp:Panel>

        <div class="stat-card">
            <div class="stat-icon-wrap green">&#128196;</div>
            <div>
                <asp:Label ID="lblTotalDoc" runat="server" CssClass="stat-value" Text="0"/>
                <div class="stat-label">Total Documents</div>
            </div>
        </div>

        <div class="stat-card">
            <div class="stat-icon-wrap orange">&#128203;</div>
            <div>
                <asp:Label ID="lblActiveTasks" runat="server" CssClass="stat-value" Text="0"/>
                <div class="stat-label">Active Tasks</div>
            </div>
        </div>

        <asp:Panel ID="pnlStatUsers" runat="server">
        <div class="stat-card">
            <div class="stat-icon-wrap purple">&#128101;</div>
            <div>
                <asp:Label ID="lblTotalUsers" runat="server" CssClass="stat-value" Text="0"/>
                <div class="stat-label">Total Users</div>
            </div>
        </div>
        </asp:Panel>

    </div>

    <!-- Departments Overview -->
    <asp:Panel ID="pnlDeptOverview" runat="server">
    <div class="card">
        <div class="card-header">
            <span class="card-title">Departments Overview</span>
        </div>
        <div class="table-wrap">
            <table>
                <thead>
                    <tr>
                        <th>Department</th>
                        <th>Programs</th>
                        <th>Documents</th>
                        <th>Tasks</th>
                        <th>Liaison Officer</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="repDeptOverView" runat="server">
                        <ItemTemplate>
                            <tr>
                                <td>
                                    <span class="dept-name">
                                        <span class="dept-dot"></span>
                                        <%# Eval("DeptName") %>
                                    </span>
                                </td>
                                <td><span class="badge badge-blue"><%# Eval("ProgramsNum") %> Programs</span></td>
                                <td><%# Eval("DocNum") %> docs</td>
                                <td><span class="badge badge-orange"><%# Eval("ActiveTasksNum") %> Tasks</span></td>
                                <td><%# Eval("LiaisonName") %></td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
        </div>
    </div>
    </asp:Panel>

    <!-- Bottom: Recent Docs + Notifications -->
    <div class="bottom-grid">

        <div class="card" style="margin-bottom:0;">
            <div class="card-header">
                <span class="card-title">Recent Documents</span>
                <asp:HyperLink ID="lnkViewAll" runat="server" NavigateUrl="~/DocLibrary.aspx" CssClass="btn-outline">View All</asp:HyperLink>
            </div>
            <div class="table-wrap">
                <table>
                    <thead>
                        <tr>
                            <th>File</th>
                            <th>Dept</th>
                            <th>Ver.</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="repRecentDoc" runat="server">
                            <ItemTemplate>
                                <tr>
                                    <td>&#128196; <%# Eval("DocName") %></td>
                                    <td><span class="badge badge-gray"><%# Eval("DocDept") %></span></td>
                                    <td>v<%# Eval("DocVersion") %></td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>
            </div>
        </div>

        <div class="card" style="margin-bottom:0;">
            <div class="card-header">
                <span class="card-title">Recent Notifications</span>
            </div>
            <asp:Repeater ID="Repeater1" runat="server">
                <ItemTemplate>
                    <div class='notif-item <%# IIf(Eval("IsRead"), "", "unread") %>'>
                        <div class='notif-dot <%# IIf(Eval("IsRead"), "read", "") %>'></div>
                        <div>
                            <div class="notif-text"><%# Eval("MessText") %></div>
                            <div class="notif-time"><%# Eval("MessTime", "{0:dd/MM/yyyy hh:mm tt}") %></div>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </div>

    </div>
</div>
</asp:Content>
