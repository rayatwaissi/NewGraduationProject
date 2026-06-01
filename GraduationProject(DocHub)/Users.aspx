<%@ Page Title="" Language="vb" AutoEventWireup="false"
    MasterPageFile="~/CommonBar.Master"
    CodeBehind="Users.aspx.vb"
    Inherits="GraduationProject_DocHub_.WebForm1"
    EnableEventValidation="false" %>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>

        .page{
            display:block;
            min-height:100vh;
        }

        .app-layout{
            display:flex;
            min-height:calc(100vh - 48px);
        }

        .main-content{
            flex:1;
            background:var(--gray-50);
            overflow:auto;
        }

        .topbar{
            background:var(--white);
            border-bottom:1px solid var(--gray-200);
            padding:13px 26px;
            display:flex;
            align-items:center;
            justify-content:space-between;
            box-shadow:var(--shadow-sm);
        }

        .topbar-title{
            font-size:16px;
            font-weight:700;
            color:var(--blue-900);
        }

        .topbar-right{
            display:flex;
            align-items:center;
            gap:10px;
        }

        .content-area{
            padding:24px;
        }

        .card{
            background:var(--white);
            border-radius:16px;
            border:1px solid var(--gray-200);
            overflow:hidden;
            box-shadow:0 2px 8px rgba(0,0,0,.04);
        }

        .card-header{
            padding:16px 20px;
            border-bottom:1px solid var(--gray-100);
        }

        .card-header h3{
            margin:0;
            font-size:18px;
            font-weight:700;
            color:var(--blue-900);
        }

        .card-body{
            padding:20px;
        }

        .grid-3{
            display:grid;
            grid-template-columns:repeat(auto-fit,minmax(260px,1fr));
            gap:16px;
        }

        .form-group{
            margin-bottom:16px;
        }

        .form-label{
            display:block;
            font-size:13px;
            font-weight:600;
            margin-bottom:6px;
            color:var(--gray-700);
        }

        .form-control{
            width:100%;
            padding:10px 12px;
            border-radius:10px;
            border:1.5px solid var(--gray-200);
            font-size:13px;
            outline:none;
            font-family:'DM Sans',sans-serif;
        }

        .form-control:focus{
            border-color:var(--blue-500);
        }


        .btn{
            display:inline-flex;
            align-items:center;
            justify-content:center;
            gap:6px;
            padding:9px 16px;
            border:none;
            border-radius:10px;
            font-size:13px;
            font-weight:600;
            cursor:pointer;
            transition:.15s;
        }

        .btn-primary{
            background:var(--blue-600);
            color:white;
        }

        .btn-primary:hover{
            background:var(--blue-700);
        }

        .btn-outline{
            background:white;
            color:var(--blue-600);
            border:1.5px solid var(--blue-600);
        }

        .btn-danger{
            background:#fff1f2;
            border:1.5px solid #fecdd3;
            color:#e11d48;
        }

        .btn-sm{
            padding:6px 12px;
            font-size:12px;
        }

        .table-wrap{
            overflow-x:auto;
        }

        table{
            width:100%;
            border-collapse:collapse;
        }

        thead th{
            background:var(--gray-50);
            padding:14px;
            text-align:left;
            font-size:11px;
            text-transform:uppercase;
            letter-spacing:.5px;
            color:var(--gray-500);
            border-bottom:1px solid var(--gray-200);
        }

        tbody td{
            padding:16px 14px;
            border-bottom:1px solid var(--gray-100);
            font-size:13px;
            color:var(--gray-700);
        }

        tbody tr:hover{
            background:var(--blue-50);
        }

        .badge{
            display:inline-flex;
            align-items:center;
            padding:4px 10px;
            border-radius:999px;
            font-size:11px;
            font-weight:700;
        }

        .badge-role{
            background:#ede9fe;
            color:#6d28d9;
        }

        .badge-active{
            background:#dcfce7;
            color:#15803d;
        }

        .badge-inactive{
            background:#fff7ed;
            color:#c2410c;
        }

        .badge-dept{
            background:#dbeafe;
            color:#1d4ed8;
        }

        .user-row-actions{
            display:flex;
            gap:6px;
        }

        .search-area{
            display:flex;
            gap:10px;
            flex-wrap:wrap;
            margin-bottom:16px;
        }

        .add-user-panel{
            margin-bottom:18px;
        }
        .form-actions{
            display:flex;
            justify-content:flex-end;
            gap:10px;
            margin-top:24px;
        }

    </style>

</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">

<div id="page-users" class="page">

    <div class="app-layout">

        <main class="main-content">

            <!-- TOP BAR -->
            <div class="topbar">

                <div class="topbar-title">
                    Manage Users
                </div>

                <div class="topbar-right">

                    <asp:Button
                        ID="btnShowAddUser"
                        runat="server"
                        Text="+ Add New User"
                        CssClass="btn btn-primary btn-sm"
                        OnClick="btnShowAddUser_Click" />

                </div>

            </div>

            <div class="content-area">

                <!-- ADD USER PANEL -->
                <asp:HiddenField ID="hfEditUserID" runat="server" Value="" />


                <asp:Panel
                    ID="pnlAddUser"
                    runat="server"
                    CssClass="card add-user-panel"
                    Visible="false">

                    <div class="card-header">
<h3><asp:Label ID="lblPanelTitle" runat="server" Text="➕ Add New User"></asp:Label></h3>
                    </div>

                    <div class="card-body">

                        <div class="grid-3">

                            <!-- FULL NAME -->

                            <div class="form-group">

                                <label class="form-label">
                                    Full Name *
                                </label>

                                <asp:TextBox
                                    ID="txtFullName"
                                    runat="server"
                                    CssClass="form-control"
                                    placeholder="e.g. Dr. Ahmad">
                                </asp:TextBox>

                            </div>

                            <!-- EMAIL -->

                            <div class="form-group">

                                <label class="form-label">
                                    Email *
                                </label>

                                <asp:TextBox
                                    ID="txtEmail"
                                    runat="server"
                                    CssClass="form-control"
                                    placeholder="ahmad@uni.edu.jo">
                                </asp:TextBox>

                            </div>

                            <!-- ROLE -->

                            <div class="form-group">

                                <label class="form-label">
                                    Role *
                                </label>

                                <asp:DropDownList
                                    ID="ddlRole"
                                    runat="server"
                                    CssClass="form-control">
                                </asp:DropDownList>

                            </div>

                            <!-- DEPARTMENT -->

                            <div class="form-group">

                                <label class="form-label">
                                    Department
                                </label>

                                <asp:DropDownList
                                    ID="ddlDepartment"
                                    runat="server"
                                    CssClass="form-control">
                                </asp:DropDownList>

                            </div>

                            <!-- PASSWORD -->

                            <div class="form-group">

                                <label class="form-label">
                                    Temporary Password *
                                </label>

                                <asp:TextBox
                                    ID="txtPassword"
                                    runat="server"
                                    TextMode="Password"
                                    CssClass="form-control">
                                </asp:TextBox>

                            </div>

                        

                        </div>
                        <!-- BUTTON -->

                            <div class="form-actions">
<asp:Button
    ID="btnCancelAdd"
    runat="server"
    Text="Cancel"
    CssClass="btn btn-outline"
    OnClick="btnCancelAdd_Click" />

                                 <asp:Button
                                     ID="btnAddUser"
                                     runat="server"
                                     Text="+ Add User"
                                     CssClass="btn btn-primary"
                                     OnClick="BtnAddUser_Click" />
                             </div>

        
                    </div>

                </asp:Panel>

                <!-- FILTERS -->

                <div class="search-area">

                    <asp:TextBox
                        ID="txtSearch"
                        runat="server"
                        CssClass="form-control"
                        placeholder=" Search users..."
                        style="max-width:250px;">
                    </asp:TextBox>

                    <asp:DropDownList
                        ID="ddlFilterRole"
                        runat="server"
                        CssClass="form-control"
                        style="width:auto;">
                        <asp:ListItem Text="All Roles" Value=""></asp:ListItem>
                    </asp:DropDownList>

                    <asp:DropDownList
                        ID="ddlFilterDepartment"
                        runat="server"
                        CssClass="form-control"
                        style="width:auto;">
                        <asp:ListItem Text="All Department" Value=""></asp:ListItem>
                    </asp:DropDownList>


                        <asp:Button ID="btnSearch" runat="server" Text="🔍 Search"
        CssClass="btn btn-primary btn-sm"
        OnClick="btnSearch_Click" />

                </div>

                <!-- USERS TABLE -->

                <div class="card">

                    <div class="card-header">

                        <h3>
                            All Users
                            <span style="font-size:12px;font-weight:400;color:var(--gray-400);">
                                <asp:Label ID="lblUsersCount" runat="server"></asp:Label>
                            </span>
                        </h3>

                    </div>

                    <div class="table-wrap">

                        <table>

                            <thead>

                                <tr>
                                    <th>Name</th>
                                    <th>Email</th>
                                    <th>Role</th>
                                    <th>Department</th>
                                    <th>Status</th>
                                    <th>Actions</th>
                                </tr>

                            </thead>

                            <tbody>

<asp:Repeater ID="rptUsers" runat="server" OnItemCommand="rptUsers_ItemCommand">
                                    <ItemTemplate>

                                        <tr>

                                            <!-- NAME -->

                                            <td>
                                                <strong>
                                                    <%# Eval("FullName") %>
                                                </strong>
                                            </td>

                                            <!-- EMAIL -->

                                            <td>
                                                <%# Eval("Email") %>
                                            </td>

                                            <!-- ROLE -->

                                            <td>

                                                <span class="badge badge-role">
                                                    <%# Eval("RoleName") %>
                                                </span>

                                            </td>

                                            <!-- DEPARTMENT -->

                                            <td>

                                                <span class="badge badge-dept">
                                                    <%# Eval("DepartmentName") %>
                                                </span>

                                            </td>

                                            <!-- STATUS -->

                                            <td>

                                                <span class='badge <%# If(Eval("Status").ToString() = "Active", "badge-active", "badge-inactive") %>'>

                                                    <%# Eval("Status") %>

                                                </span>

                                            </td>

                                            <!-- ACTIONS -->

                                            <td>

                                                <div class="user-row-actions">

                                                    <asp:Button
                                                        ID="btnEdit"
                                                        runat="server"
                                                        Text="✏️ Edit"
                                                        CssClass="btn btn-outline btn-sm"
                                                            CommandName="EditUser"

                                                        CommandArgument='<%# Eval("UserID") %>' />
<asp:Button ID="btnDeactivate" runat="server"
    Text='<%# If(Eval("Status").ToString() = "Active", "Deactivate", "Activate") %>'
    CssClass='<%# If(Eval("Status").ToString() = "Active", "btn btn-danger btn-sm", "btn btn-primary btn-sm") %>'
    CommandName='<%# If(Eval("Status").ToString() = "Active", "DeactivateUser", "ActivateUser") %>'
    CommandArgument='<%# Eval("UserID") %>'
    OnClientClick='<%# If(Eval("Status").ToString() = "Active", "return confirm(""Are you sure you want to deactivate this user?"");", "return confirm(""Are you sure you want to activate this user?"");") %>' />                                                </div>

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