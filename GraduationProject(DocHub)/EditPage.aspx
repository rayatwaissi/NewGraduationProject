<%@ Page Language="vb"
    AutoEventWireup="true"
    MasterPageFile="~/CommonBar.Master"
    CodeBehind="EditPage.aspx.vb"
    Inherits="GraduationProject_DocHub_.EditPage"
%>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=DM+Sans:wght@300;400;500;600;700&family=Playfair+Display:wght@600&display=swap" rel="stylesheet"/>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        :root {
            --blue-900:#0a2342; --blue-800:#1a3a5c; --blue-700:#1e4d8c;
            --blue-600:#1f6fb2; --blue-500:#2589d6; --blue-400:#4da6e8;
            --blue-100:#e8f4fd; --blue-50:#f0f8ff;
            --white:#ffffff; --gray-50:#f8fafc; --gray-100:#f1f5f9;
            --gray-200:#e2e8f0; --gray-300:#cbd5e1; --gray-400:#94a3b8;
            --gray-500:#64748b; --gray-700:#334155; --gray-900:#0f172a;
            --success:#16a34a; --warning:#d97706; --danger:#dc2626;
            --shadow-sm:0 1px 3px rgba(0,0,0,0.08);
            --shadow-md:0 4px 16px rgba(10,35,66,0.10);
            --shadow-lg:0 8px 32px rgba(10,35,66,0.14);
            --radius:10px; --radius-lg:16px;
        }
        *{box-sizing:border-box;margin:0;padding:0;}
        body{font-family:'DM Sans',sans-serif;background:#e8eef5;color:var(--gray-900);}
        .page{display:block;min-height:100vh;}
        .app-layout{display:flex;min-height:calc(100vh - 48px);}
        .main-content{flex:1;background:var(--gray-50);overflow:auto;}
        .topbar{background:var(--white);border-bottom:1px solid var(--gray-200);padding:13px 26px;display:flex;align-items:center;justify-content:space-between;box-shadow:var(--shadow-sm);}
        .topbar-title{font-size:16px;font-weight:700;color:var(--blue-900);}
        .content-area{padding:24px;}
        .card{background:var(--white);border-radius:var(--radius-lg);box-shadow:var(--shadow-sm);border:1px solid var(--gray-200);overflow:hidden;}
        .card-header{padding:14px 18px;border-bottom:1px solid var(--gray-100);display:flex;align-items:center;justify-content:space-between;}
        .card-body{padding:18px;}
        .upload-zone{border:2px dashed #93c5fd;border-radius:var(--radius-lg);padding:32px;text-align:center;background:var(--blue-50);cursor:pointer;}
        .upload-icon{font-size:32px;margin-bottom:8px;}
        .grid-3{display:grid;grid-template-columns:1fr 1fr 1fr;gap:14px;}
        .form-group{margin-bottom:16px;}
        .form-label{display:block;font-size:12.5px;font-weight:600;color:var(--gray-700);margin-bottom:5px;}
        .form-control{width:100%;padding:8px 12px;border-radius:8px;border:1.5px solid var(--gray-200);font-size:13px;font-family:'DM Sans',sans-serif;color:var(--gray-900);background:var(--white);outline:none;transition:border .15s;}
        .divider{border:none;border-top:1px solid var(--gray-100);margin:16px 0;}
        .btn{display:inline-flex;align-items:center;gap:5px;padding:7px 16px;border-radius:8px;font-size:13px;font-family:'DM Sans',sans-serif;font-weight:600;cursor:pointer;border:none;transition:all .15s;}
        .btn-outline{background:transparent;border:1.5px solid var(--blue-600);color:var(--blue-600);}
        .btn-sm{padding:5px 11px;font-size:12px;}
        .btn-ghost{background:transparent;border:1.5px solid var(--gray-200);color:var(--gray-500);}
        .btn-primary{background:var(--blue-600);color:#fff;}
        .dept-item{flex:1;padding:14px;text-align:center;cursor:pointer;border-right:1px solid var(--gray-100);border-bottom:3px solid transparent;transition:all .15s;}
        .person-item{padding:10px 14px;cursor:pointer;border-bottom:1px solid var(--gray-100);font-size:13px;}
        .person-item:hover{background:var(--blue-50);}
        .description-box{resize:none;height:90px;overflow-y:auto;}
        .info{background:#2c4659;height:auto;margin-bottom:10px;margin-top:0px;padding-top:10px;padding-bottom:10px;display:flex;flex-direction:column;align-items:center;gap:10px;}
        .infoItem{display:flex;gap:4px;}
        .infoLabel{margin:0;font-size:15px;color:#f5f8f8;font-weight:200;}
        .infoItem h5{margin:0;font-size:15px;color:#f5f8f8;font-weight:200;}
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
<script>

    function addPersonToList() {
        const id = document.getElementById('<%= hfSelectedPersonID.ClientID %>').value;
        const name = document.getElementById('<%= hfSelectedPerson.ClientID %>').value;
        const role = document.getElementById('<%= hfSelectedRole.ClientID %>').value;
        const dept = document.getElementById('<%= hfSelectedDeptName.ClientID %>').value;

        if (!name) return;

        const existing = document.querySelectorAll('[data-person-id="' + id + '"]');
        if (existing.length > 0) { closePopup(); return; }

        const div = document.createElement('div');
        div.setAttribute('data-person-id', id);
        div.style = 'display:flex;align-items:center;gap:14px;padding:11px 14px;border-bottom:1px solid var(--gray-100)';
        div.innerHTML = `
    <div style="flex:1">
        <div class="person-name" style="font-size:13px;font-weight:600">${name}</div>
        <div class="person-role" style="font-size:11px;color:var(--gray-400)">${role}${dept ? ' · ' + dept : ''}</div>
        <span style="background:#fee2e2;color:#dc2626;border-radius:4px;padding:1px 6px;font-size:10px;font-weight:700;margin-left:4px;">
            ✕ No Access
        </span>
    </div>
            <select style="font-size:12.5px;border:1.5px solid var(--gray-200);border-radius:7px;padding:5px 9px;">
                <option value="View Only">View Only</option>
                <option value="View + Download">View + Download</option>
                <option value="Edit">Edit</option>
                <option value="Full Access">Full Access</option>
            </select>
            <label style="display:flex;align-items:center;gap:5px;font-size:12px;color:var(--gray-600);white-space:nowrap;">
                <input type="checkbox" class="notify-checkbox"/> Notify
            </label>
            <button type="button" onclick="removePerson(this)"
                style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">
                &times;</button>`;

        document.getElementById('manualAccessList').appendChild(div);
        updateAccessJSON();
        closePopup();
    }

    function removePerson(btn) {
        btn.closest('[data-person-id]').remove();
        updateAccessJSON();
    }

    function updateAccessJSON() {
        const items = document.querySelectorAll('#manualAccessList [data-person-id]');
        const list = [];
        items.forEach(item => {
            const sel = item.querySelector('select');
            list.push({
                PersonID: item.getAttribute('data-person-id'),
                PersonName: item.querySelector('.person-name').textContent.trim(),
                PersonRole: item.querySelector('.person-role').textContent.trim(),
                AccessLevel: sel ? sel.value : 'View Only',
                Notify: item.querySelector('.notify-checkbox') ? item.querySelector('.notify-checkbox').checked : false
            });
        });
        document.getElementById('<%= hfAccessListJSON.ClientID %>').value = JSON.stringify(list);
    }
    function collectAllAccessLevels() {
        updateAccessJSON(); // manualAccessList

        // Liaisons (repLiaison) + AccessList (repAccessList) — كلهم في #access-list
        const allItems = document.querySelectorAll('#access-list [data-person-id]');
        const liaisonList = [];

        allItems.forEach(item => {
            const pid = item.getAttribute('data-person-id');
            const sel = item.querySelector('select');
            if (!sel) return;

            const nameEl = item.querySelector('[style*="font-weight:600"]');
            const roleEl = item.querySelector('[style*="gray-400"]');
            const notifyChk = item.querySelector('.notify-checkbox');

            liaisonList.push({
                PersonID: pid,
                PersonName: nameEl ? nameEl.textContent.trim() : '',
                PersonRole: roleEl ? roleEl.textContent.trim() : '',
                AccessLevel: sel.value,
                Notify: notifyChk ? notifyChk.checked : false
            });
        });

        document.getElementById('<%= hfLiaisonAccessJSON.ClientID %>').value = JSON.stringify(liaisonList);
    }
    function pageLoad() {
        const deptsVal = document.getElementById('<%= hfSelectedDepts.ClientID %>').value;
        if (deptsVal) {
            selected.clear();
            deptsVal.split(',').forEach(function (id) {
                if (!id) return;
                selected.add(id);
                const el = document.getElementById('dept-' + id);
                if (el) {
                    el.style.borderBottom = '3px solid #16a34a';
                    el.style.background = '#f0fdf4';
                }
            });
        }
        restoreSelectedPrograms();
    }

    function restoreSelectedPrograms() {
        const hidden = document.getElementById('<%= hfSelectedPrograms.ClientID %>').value;
        if (!hidden) return;
        hidden.split(',').forEach(function (id) {
            if (!id) return;
            const el = document.getElementById('program-' + id);
            if (el) {
                el.style.borderBottom = '3px solid #16a34a';
                el.style.background = '#f0fdf4';
            }
        });
    }

    function searchPersons(value) {
        __doPostBack('<%= txtPersonSearch.UniqueID %>', value);
    }

    const selected = new Set();

    function toggleDept(el, key) {
        if (selected.has(key)) {
            selected.delete(key);
            el.style.borderBottom = '3px solid transparent';
            el.style.background = '';
        } else {
            selected.add(key);
            el.style.borderBottom = '3px solid #16a34a';
            el.style.background = '#f0fdf4';
        }
        document.getElementById('<%= hfSelectedDepts.ClientID %>').value = Array.from(selected).join(',');
        __doPostBack('<%= upLiaison.ClientID %>', Array.from(selected).join(','));
    }

    function toggleAll(chk) {
        const depts = document.querySelectorAll('[id^="dept-"]');
        depts.forEach(el => {
            const key = el.id.replace('dept-', '');
            if (chk.checked) {
                selected.add(key);
                el.style.borderBottom = '3px solid #16a34a';
                el.style.background = '#f0fdf4';
            } else {
                selected.delete(key);
                el.style.borderBottom = '3px solid transparent';
                el.style.background = '';
            }
        });
        document.getElementById('<%= hfSelectedDepts.ClientID %>').value = Array.from(selected).join(',');
        __doPostBack('<%= upLiaison.ClientID %>', Array.from(selected).join(','));
    }

    let selectedPrograms = new Set();

    function toggleProgram(el, key) {
        if (selectedPrograms.has(key)) {
            selectedPrograms.delete(key);
            el.style.borderBottom = '3px solid transparent';
            el.style.background   = '';
        } else {
            selectedPrograms.add(key);
            el.style.borderBottom = '3px solid #16a34a';
            el.style.background   = '#f0fdf4';
        }
        document.getElementById('<%= hfSelectedPrograms.ClientID %>').value = Array.from(selectedPrograms).join(',');
    }

    function toggleAllPrograms(chk) {
        const programs = document.querySelectorAll('[id^="program-"]');
        programs.forEach(el => {
            const key = el.id.replace('program-', '');
            if (chk.checked) {
                selectedPrograms.add(key);
                el.style.borderBottom = '3px solid #16a34a';
                el.style.background   = '#f0fdf4';
            } else {
                selectedPrograms.delete(key);
                el.style.borderBottom = '3px solid transparent';
                el.style.background   = '';
            }
        });
        document.getElementById('<%= hfSelectedPrograms.ClientID %>').value = Array.from(selectedPrograms).join(',');
    }

    function showAddPersonPopup() {
        document.getElementById('addPersonPopup').style.display = 'flex';
    }

    function closePopup() {
        document.getElementById('addPersonPopup').style.display = 'none';
        document.getElementById('<%= txtPersonSearch.ClientID %>').value    = '';
        document.getElementById('<%= hfSelectedPerson.ClientID %>').value   = '';
        document.getElementById('<%= hfSelectedRole.ClientID %>').value     = '';
        document.getElementById('<%= hfSelectedDeptName.ClientID %>').value = '';
    }

    function selectPerson(el, id, name, role, dept) {
        document.querySelectorAll('.person-item').forEach(d => d.style.background = '');
        el.style.background = 'var(--blue-50)';
        document.getElementById('<%= hfSelectedPersonID.ClientID %>').value  = id;
        document.getElementById('<%= hfSelectedPerson.ClientID %>').value    = name;
        document.getElementById('<%= hfSelectedRole.ClientID %>').value      = role;
        document.getElementById('<%= hfSelectedDeptName.ClientID %>').value  = dept || '';
    }

    window.addEventListener('load', function () {
        var fu = document.getElementById('<%= fuDocument.ClientID %>');
        if (fu) {
            fu.addEventListener('change', function () {
                var name = this.files[0] ? this.files[0].name : 'Drag & drop your file here';
                document.getElementById('fileNameDisplay').innerHTML = '<strong>' + name + '</strong>';
            });
        }
    });

</script>

<asp:ScriptManager ID="ScriptManager1" runat="server"/>

<asp:HiddenField ID="hfSelectedPerson"    runat="server"/>
<asp:HiddenField ID="hfSelectedRole"      runat="server"/>
<asp:HiddenField ID="hfSelectedDepts"     runat="server"/>
<asp:HiddenField ID="hfSelectedPrograms"  runat="server"/>
<asp:HiddenField ID="hfSelectedPersonID"  runat="server"/>
<asp:HiddenField ID="hfAccessListJSON"    runat="server"/>
<asp:HiddenField ID="hfLiaisonAccessJSON" runat="server"/>
<asp:HiddenField ID="hfSelectedDeptName"  runat="server"/>
<asp:HiddenField ID="hfAssigneeID"        runat="server"/>

<div id="page-dean-upload" class="page">
  <div class="app-layout">
    <main class="main-content">

      <div class="topbar">
        <div class="topbar-title">Edit Document</div>
      </div>

      <div class="content-area" style="max-width:100%;">
        <div class="card">
          <div class="card-header">
            <h3>Upload New Document Version</h3>
          </div>

          <div class="card-body">

            <!-- Info Bar -->
            <asp:Panel ID="Panel1" runat="server" CssClass="info">
              <div class="infoItem">
                <asp:Label ID="lblCurrentlyEditing" runat="server" CssClass="infoLabel"/>
              </div>
              <div class="infoItem">
                <asp:Label ID="lblLastEdited" runat="server" CssClass="infoLabel"/>
              </div>
              <div class="infoItem">
                <asp:Label ID="lblVersion" runat="server" CssClass="infoLabel"/>
              </div>
            </asp:Panel>

            <!-- File Upload -->
            <asp:FileUpload ID="fuDocument" runat="server" Style="display:none"/>
            <div class="upload-zone" style="margin-bottom:18px;"
                 onclick="document.getElementById('<%= fuDocument.ClientID %>').click()">
              <div class="upload-icon">&#128194;</div>
              <p id="fileNameDisplay"><strong>Drag & drop your file here</strong></p>
              <p style="margin-top:3px;font-size:12.5px;color:var(--gray-500);">
                or <strong style="color:var(--blue-600)">Browse Files</strong> · PDF, Word, Excel
              </p>
            </div>

            <!-- Document Info -->
            <div style="font-size:11.5px;font-weight:700;color:var(--blue-700);text-transform:uppercase;letter-spacing:.6px;margin-bottom:12px;">
              Edit Document Information
            </div>

            <div class="grid-3">
              <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" Text="Document Name *"/>
                <asp:TextBox ID="txtDocName" runat="server" CssClass="form-control" placeholder="Enter document name"/>
              </div>
              <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" Text="Category *"/>
                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control"/>
              </div>
              <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" Text="Academic Year"/>
                <asp:DropDownList ID="ddlAcademicYear" runat="server" CssClass="form-control"/>
              </div>
            </div>

            <div class="form-group">
              <asp:Label runat="server" CssClass="form-label" Text="Description"/>
              <asp:TextBox ID="txtDescription" runat="server"
                           CssClass="form-control description-box"
                           TextMode="MultiLine" Rows="2"
                           placeholder="Optional description..."/>
            </div>

            <hr class="divider"/>

            <!-- Department & Access Control -->
            <div style="font-size:11.5px;font-weight:700;color:var(--blue-700);text-transform:uppercase;letter-spacing:.6px;margin-bottom:12px;">
              Edit Department & Access Control
            </div>

            <div style="background:var(--white);border:1.5px solid var(--gray-200);border-radius:10px;overflow:hidden;">

              <!-- Departments Header -->
              <div style="padding:9px 14px;background:var(--gray-50);border-bottom:1px solid var(--gray-200);display:flex;justify-content:space-between;align-items:center;">
                <asp:Label runat="server" style="font-size:11px;font-weight:700;color:var(--gray-500);" Text="SELECT DEPARTMENTS"/>
                <label style="display:flex;align-items:center;gap:5px;font-size:12px;color:var(--blue-600);font-weight:600;cursor:pointer;">
                  <asp:CheckBox ID="chkAll" runat="server" onclick="toggleAll(this)"/>
                  All Departments
                </label>
              </div>

              <div style="display:flex;border-bottom:1px solid var(--gray-200);">
                <asp:Repeater ID="repDepts" runat="server">
                  <ItemTemplate>
                    <div id='dept-<%# Eval("DeptID") %>'
                         onclick='toggleDept(this,"<%# Eval("DeptID") %>")'
                         class="dept-item">
                      <div style="font-size:13px;font-weight:600;"><%# Eval("DeptName") %></div>
                    </div>
                  </ItemTemplate>
                </asp:Repeater>
              </div>

              <!-- Programs -->
              <div style="margin-top:0;background:var(--white);border-top:1.5px solid var(--gray-200);">
                <div style="padding:9px 14px;background:var(--gray-50);border-bottom:1px solid var(--gray-200);display:flex;justify-content:space-between;align-items:center;">
                  <asp:Label runat="server" style="font-size:11px;font-weight:700;color:var(--gray-500);" Text="SELECT PROGRAMS"/>
                  <label style="display:flex;align-items:center;gap:5px;font-size:12px;color:var(--blue-600);font-weight:600;cursor:pointer;">
                    <asp:CheckBox ID="chkAllPrograms" runat="server" onclick="toggleAllPrograms(this)"/>
                    All Programs
                  </label>
                </div>

                <asp:UpdatePanel ID="upLiaison" runat="server" UpdateMode="Conditional">
                  <ContentTemplate>

                    <div style="display:flex;border-bottom:1px solid var(--gray-200);flex-wrap:wrap;">
                      <asp:Repeater ID="repPrograms" runat="server">
                        <ItemTemplate>
                          <div id='program-<%# Eval("ProgramID") %>'
                               class="dept-item" style="min-width:220px;"
                               onclick='toggleProgram(this,"<%# Eval("ProgramID") %>")'>
                            <div style="font-size:13px;font-weight:600;"><%# Eval("ProgramName") %></div>
<div style="font-size:11px;color:var(--gray-400);margin-top:4px;"><%# Eval("DeptName") %></div>
                          </div>
                        </ItemTemplate>
                      </asp:Repeater>
                    </div>

                    <!-- Access List Header -->
                    <div style="padding:9px 14px;background:var(--gray-50);border-bottom:1px solid var(--gray-200);display:flex;align-items:center;justify-content:space-between;">
                      <asp:Label runat="server" style="font-size:11px;font-weight:700;color:var(--gray-500);" Text="ACCESS LIST"/>
                      <asp:Button ID="btnAddPerson" runat="server" CssClass="btn btn-outline btn-sm"
                                  Text="+ Add Person"
                                  OnClientClick="showAddPersonPopup(); return false;"
                                  CausesValidation="false"/>
                    </div>

                    <!-- Access List -->
                    <div id="access-list">

                      <!-- الأشخاص الموجودين أصلاً في الداتابيس -->
                      <asp:Repeater ID="repAccessList" runat="server">
                        <ItemTemplate>
                          <div data-person-id='<%# Eval("PersonID") %>'
                               style="display:flex;align-items:center;gap:14px;padding:11px 14px;border-bottom:1px solid var(--gray-100);">
                            <div style="flex:1;">
                              <div style="font-size:13px;font-weight:600;"><%# Eval("PersonName") %></div>
                              <div style="font-size:11px;color:var(--gray-400);"><%# Eval("PersonRole") %>  <%# If(Eval("DeptName") IsNot Nothing AndAlso Eval("DeptName").ToString() <> "",
          " · " & Eval("DeptName").ToString(), "") %></div>
                            <span style="background:#dcfce7;color:#16a34a;border-radius:4px;padding:1px 6px;font-size:10px;font-weight:700;margin-left:4px;">
                                   ✓ Has Access
                            </span>
                            </div>
                            <select style="font-size:12.5px;border:1.5px solid var(--gray-200);border-radius:7px;padding:5px 9px;">
                              <option value="View Only"      <%# If(Eval("AccessLevel").ToString() = "View Only",      "selected", "") %>>View Only</option>
                              <option value="View + Download"<%# If(Eval("AccessLevel").ToString() = "View + Download","selected", "") %>>View + Download</option>
                              <option value="Edit"           <%# If(Eval("AccessLevel").ToString() = "Edit",           "selected", "") %>>Edit</option>
                              <option value="Full Access"    <%# If(Eval("AccessLevel").ToString() = "Full Access",    "selected", "") %>>Full Access</option>
                            </select>
                            <label style="display:flex;align-items:center;gap:5px;font-size:12px;color:var(--gray-600);white-space:nowrap;">
                              <input type="checkbox" class="notify-checkbox"/> Notify
                            </label>
                            <button type="button" onclick="removePerson(this)"
                                    style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">&times;</button>
                          </div>
                        </ItemTemplate>
                      </asp:Repeater>

                      <!-- Liaisons من الأقسام المحددة -->
                      <asp:Repeater ID="repLiaison" runat="server">
                        <ItemTemplate>
                          <div data-person-id='<%# Eval("UserID") %>'
                               style="display:flex;align-items:center;gap:10px;padding:11px 14px;border-top:1px solid var(--gray-100);">
                            <div style="flex:1;">
                              <div style="font-size:13px;font-weight:600;"><%# Eval("LiaisonName") %></div>
                              <div style="font-size:11px;color:var(--gray-400);"><%# Eval("LiaisonRole") %> · <%# Eval("DeptCode") %></div>
                            <span style="background:#fee2e2;color:#dc2626;border-radius:4px;padding:1px 6px;font-size:10px;font-weight:700;margin-left:4px;">
    ✕ No Access
</span>
                            </div>
                            <select style="font-size:12.5px;border:1.5px solid var(--gray-200);border-radius:7px;padding:5px 9px;">
                              <option value="View Only">View Only</option>
                              <option value="View + Download">View + Download</option>
                              <option value="Edit">Edit</option>
                              <option value="Full Access">Full Access</option>
                            </select>
                            <label style="display:flex;align-items:center;gap:5px;font-size:12px;color:var(--gray-600);white-space:nowrap;">
                              <input type="checkbox" class="notify-checkbox"/> Notify
                            </label>
                            <button type="button" onclick="removePerson(this)"
                                    style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">&times;</button>
                          </div>
                        </ItemTemplate>
                        <FooterTemplate>
                          
                        </FooterTemplate>
                      </asp:Repeater>

                    </div>

                  </ContentTemplate>
                </asp:UpdatePanel>

              </div>
            </div>

            <!-- Manual Access List (أشخاص مضافين يدوياً) -->
            <div id="manualAccessList"></div>

            <!-- Popup -->
            <div id="addPersonPopup"
                 onclick="if(event.target===this)closePopup()"
                 style="display:none;position:fixed;inset:0;background:rgba(0,0,0,0.3);z-index:1000;align-items:center;justify-content:center;">
              <div style="background:var(--white);border-radius:14px;padding:22px;width:380px;box-shadow:var(--shadow-lg);">
                <asp:Label runat="server" style="font-size:14px;font-weight:700;display:block;margin-bottom:14px;" Text="Add Person"/>

                <asp:TextBox ID="txtPersonSearch" runat="server"
                             CssClass="form-control"
                             placeholder="Search name or role..."
                             style="margin-bottom:12px;"
                             AutoPostBack="true"
                             OnTextChanged="txtPersonSearch_TextChanged"
                             onkeyup="searchPersons(this.value)"/>

                <asp:UpdatePanel ID="upPersonSearch" runat="server" UpdateMode="Conditional">
                  <ContentTemplate>
                    <div style="border:1.5px solid var(--gray-200);border-radius:8px;overflow:hidden;max-height:200px;overflow-y:auto;">
                      <asp:Repeater ID="repPersonList" runat="server">
                        <ItemTemplate>
                          <div class="person-item"
                               onclick="selectPerson(this,
                                        '<%# Eval("PersonID") %>',
                                        '<%# Eval("PersonName") %>',
                                        '<%# Eval("PersonRole") %>',
                                        '<%# Eval("DeptName") %>')">
                            <div style="font-weight:600;"><%# Eval("PersonName") %></div>
                            <div style="font-size:11px;color:var(--gray-400);"><%# Eval("PersonRole") %> · <%# Eval("DeptName") %></div>
                          </div>
                        </ItemTemplate>
                      </asp:Repeater>
                    </div>
                  </ContentTemplate>
                  <Triggers>
                    <asp:AsyncPostBackTrigger ControlID="txtPersonSearch" EventName="TextChanged"/>
                  </Triggers>
                </asp:UpdatePanel>

                <div style="display:flex;gap:8px;justify-content:flex-end;margin-top:14px;">
                  <asp:Button ID="btnPopupCancel" runat="server" CssClass="btn btn-ghost btn-sm"
                              Text="Cancel" OnClientClick="closePopup(); return false;"/>
                  <button type="button" class="btn btn-primary btn-sm" onclick="addPersonToList()">Add</button>
                </div>
              </div>
            </div>

            <!-- Page Buttons -->
            <div style="display:flex;gap:20px;justify-content:center;margin-top:20px;margin-bottom:20px;">
              <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-ghost"
                          Text="Cancel" CausesValidation="false"
                          OnClick="btnCancel_Click"/>
              <asp:Button ID="btnUpload" runat="server" CssClass="btn btn-primary"
                          Text="Save Changes"
                          OnClick="btnUpload_Click"
                          CausesValidation="false"
                          OnClientClick="collectAllAccessLevels();"/>
            </div>

          </div>
        </div>
      </div>
    </main>
  </div>
</div>

</asp:Content>