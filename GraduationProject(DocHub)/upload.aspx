<%@ Page Language="vb"
    MasterPageFile="~/CommonBar.Master"
    CodeBehind="upload.aspx.vb"
    Inherits="GraduationProject_DocHub_.upload"
%>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=DM+Sans:wght@300;400;500;600;700&family=Playfair+Display:wght@600&display=swap" rel="stylesheet"/>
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
        .description-box{
    resize:none;
    height:90px;
    overflow-y:auto;
}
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
        if (existing.length > 0) {
            resetPopup();
            return;
        }

        const div = document.createElement('div');
        div.setAttribute('data-person-id', id);
        div.style = 'display:flex;align-items:center;gap:14px;padding:11px 14px;border-bottom:1px solid var(--gray-100)';
         div.innerHTML = `
    <div style="flex:1">
        <div class="person-name" style="font-size:13px;font-weight:600">${name}</div>
        <div class="person-role" style="font-size:11px;color:var(--gray-400)">${role}${dept ? ' \u00B7 ' + dept : ''}</div>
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
        resetPopup();
    }
     // أضيفي الدالة
     function resetPopup() {
         document.getElementById('<%= hfSelectedPerson.ClientID %>').value = '';
         document.getElementById('<%= hfSelectedPersonID.ClientID %>').value = '';
    document.getElementById('<%= hfSelectedRole.ClientID %>').value = '';
         document.getElementById('<%= hfSelectedDeptName.ClientID %>').value = '';
         document.querySelectorAll('.person-item').forEach(d => d.style.background = '');
     }
     function removePerson(btn) {
         const item = btn.closest('[data-person-id]');
         const isManual = item.closest('#manualAccessList') !== null;

         if (!isManual) {
             const pid = item.getAttribute('data-person-id');
             const hf = document.getElementById('<%= hfRemovedPersons.ClientID %>');
            const current = hf.value ? hf.value.split(',') : [];
            if (!current.includes(pid)) current.push(pid);
            hf.value = current.join(',');
        }

        item.remove();
        if (isManual) updateAccessJSON();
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
                 AccessLevel: sel ? sel.value : 'View',
                 Notify: item.querySelector('.notify-checkbox') ? item.querySelector('.notify-checkbox').checked : false
             });
         });
         document.getElementById('<%= hfAccessListJSON.ClientID %>').value = JSON.stringify(list);
     }



     function pageLoad() {
         // استعادة تلوين الأقسام
         const deptsVal = document.getElementById('<%= hfSelectedDepts.ClientID %>').value;
    if (deptsVal) {
        selected.clear();
        deptsVal.split(',').forEach(function(id) {
            if (!id) return;
            selected.add(id);
            const el = document.getElementById('dept-' + id);
            if (el) {
                el.style.borderBottom = '3px solid #16a34a';
                el.style.background = '#f0fdf4';
            }
        });
    }

    // استعادة البرامج
    restoreSelectedPrograms();

    // استعادة manualAccessList
         const json = document.getElementById('<%= hfAccessListJSON.ClientID %>').value;
         if (!json || json === '[]') return;
         try {
             const container = document.getElementById('manualAccessList');
             container.innerHTML = '';
             JSON.parse(json).forEach(item => {
                 const div = document.createElement('div');
                 div.setAttribute('data-person-id', item.PersonID);
                 div.style = 'display:flex;align-items:center;gap:14px;padding:11px 14px;border-bottom:1px solid var(--gray-100)';
                 div.innerHTML = `
                <div style="flex:1">
                    <div class="person-name" style="font-size:13px;font-weight:600">${item.PersonName}</div>
<div class="person-role" style="font-size:11px;color:var(--gray-400)">${item.PersonRole}</div>                </div>
               <select style="font-size:12.5px;border:1.5px solid var(--gray-200);border-radius:7px;padding:5px 9px;">
    <option value="View Only" ${item.AccessLevel === 'View Only' ? 'selected' : ''}>View Only</option>
    <option value="View + Download" ${item.AccessLevel === 'View + Download' ? 'selected' : ''}>View + Download</option>
    <option value="Edit" ${item.AccessLevel === 'Edit' ? 'selected' : ''}>Edit</option>
    <option value="Full Access" ${item.AccessLevel === 'Full Access' ? 'selected' : ''}>Full Access</option>
</select>
                <label style="display:flex;align-items:center;gap:5px;font-size:12px;color:var(--gray-600);white-space:nowrap;">
                    <input type="checkbox" class="notify-checkbox" ${item.Notify ? 'checked' : ''}/> Notify
                </label>
                <button type="button" onclick="removePerson(this)"
                    style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">
                    &times;</button>`;
                 container.appendChild(div);
             });
         } catch (e) { }
     }
     function searchPersons(value) {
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

         const val = Array.from(selected).join(',');
         document.getElementById('<%= hfSelectedDepts.ClientID %>').value = val;
         __doPostBack('<%= upLiaison.ClientID %>', val);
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
    const val = Array.from(selected).join(',');
    document.getElementById('<%= hfSelectedDepts.ClientID %>').value = val;
    __doPostBack('<%= upLiaison.ClientID %>', val);
}
     let selectedPrograms = new Set();
     function toggleProgram(el, key) {

         if (selectedPrograms.has(key)) {

             selectedPrograms.delete(key);

             el.style.borderBottom = '3px solid transparent';
             el.style.background = '';

         } else {

             selectedPrograms.add(key);

             el.style.borderBottom = '3px solid #16a34a';
             el.style.background = '#f0fdf4';
         }

         document.getElementById('<%= hfSelectedPrograms.ClientID %>').value =
            Array.from(selectedPrograms).join(',');
    }

     function toggleAllPrograms(chk) {

         const programs = document.querySelectorAll('[id^="program-"]');

         programs.forEach(el => {

             const key = el.id.replace('program-', '');


             if (chk.checked) {

                 selectedPrograms.add(key);

                 el.style.borderBottom = '3px solid #16a34a';
                 el.style.background = '#f0fdf4';

             } else {

                 selectedPrograms.delete(key);

                 el.style.borderBottom = '3px solid transparent';
                 el.style.background = '';
             }
         });

         document.getElementById('<%= hfSelectedPrograms.ClientID %>').value =
        Array.from(selectedPrograms).join(',');
}

    

     function showAddPersonPopup() {
         document.getElementById('addPersonPopup').style.display = 'flex';
     }

     function closePopup() {
         document.getElementById('addPersonPopup').style.display = 'none';
         document.getElementById('<%= txtPersonSearch.ClientID %>').value = '';
        document.getElementById('<%= hfSelectedPerson.ClientID %>').value = '';
        document.getElementById('<%= hfSelectedRole.ClientID %>').value = '';
    }

     function selectPerson(el, id, name, role, dept) {
         document.querySelectorAll('.person-item').forEach(d => d.style.background = '');
         el.style.background = 'var(--blue-50)';
         document.getElementById('<%= hfSelectedPersonID.ClientID %>').value = id;
        document.getElementById('<%= hfSelectedPerson.ClientID %>').value = name;
    document.getElementById('<%= hfSelectedRole.ClientID %>').value = role;
        document.getElementById('<%= hfSelectedDeptName.ClientID %>').value = dept || '';
    }
    
     function restoreSelectedPrograms() {

         const hidden = document.getElementById('<%= hfSelectedPrograms.ClientID %>').value;

         if (!hidden) return;

         selectedPrograms = new Set(); // إعادة بناء set

         hidden.split(',').forEach(function (id) {

             if (!id) return;

             selectedPrograms.add(id);

             const el = document.getElementById('program-' + id);

             if (el) {
                 el.style.borderBottom = '3px solid #16a34a';
                 el.style.background = '#f0fdf4';
             }
         });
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



     function collectAllAccessLevels() {
         updateAccessJSON();

         // اجمع الـ IDs اللي اتضافوا manually عشان ما تكررهم
         const manualIDs = new Set();
         document.querySelectorAll('#manualAccessList [data-person-id]').forEach(item => {
             manualIDs.add(item.getAttribute('data-person-id'));
         });

         const liaisonItems = document.querySelectorAll('#access-list [data-person-id]');
         const liaisonList = [];
         const removedIDs = document.getElementById('<%= hfRemovedPersons.ClientID %>').value
        .split(',').filter(x => x.trim() !== '');

    liaisonItems.forEach(item => {
        const pid = item.getAttribute('data-person-id');
        if (removedIDs.includes(pid)) return;
        if (manualIDs.has(pid)) return; // ← الجديد: تجاهل لو موجود في manual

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

        document.getElementById('<%= hfLiaisonAccessJSON.ClientID %>').value =
            JSON.stringify(liaisonList);
    }

 </script>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <asp:ScriptManager ID="ScriptManager1" runat="server">
    <Scripts></Scripts>
</asp:ScriptManager>
    
    
    <asp:HiddenField ID="hfSelectedPerson" runat="server"/>
<asp:HiddenField ID="hfSelectedRole" runat="server"/>
<asp:HiddenField ID="hfSelectedDepts" runat="server"/>

<asp:HiddenField ID="hfSelectedPrograms" runat="server"/>
<asp:HiddenField ID="hfSelectedPersonID" runat="server"/> 
    <asp:HiddenField ID="hfRemovedPersons" runat="server"/>
    <asp:HiddenField ID="hfLiaisonAccessJSON" runat="server"/>
    <asp:HiddenField ID="hfSelectedDeptName" runat="server"/>
<div id="page-dean-upload" class="page">
  <div class="app-layout">
    <main class="main-content">

      <div class="topbar">
        <div class="topbar-title">Upload Document</div>
      </div>

      <div class="content-area" style="max-width:100%;">
        <div class="card">
          <div class="card-header">
            <h3>New Document</h3>
          </div>
<div class="card-body">


 <asp:FileUpload ID="fuDocument" runat="server" Style="display:none"/>
<div class="upload-zone" style="margin-bottom:18px;cursor:pointer;"
     onclick="document.getElementById('<%= fuDocument.ClientID %>').click()">
  <div class="upload-icon">&#128194;</div>
  <p id="fileNameDisplay"><strong>Drag & drop your file here</strong></p>
  <p style="margin-top:3px;font-size:12.5px;color:var(--gray-500);">
    or <strong style="color:var(--blue-600)">Browse Files</strong> · PDF, Word, Excel
  </p>
</div>

            <!-- Document Info -->
            <div style="font-size:11.5px;font-weight:700;color:var(--blue-700);text-transform:uppercase;letter-spacing:.6px;margin-bottom:12px;">
              Document Information
            </div>

            <div class="grid-3">
                <!--Doc Name -->
              <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" Text="Document Name *"/>
                <asp:TextBox ID="txtDocName" runat="server" CssClass="form-control" placeholder="Enter document name"/>
              </div>
                <!-- Category -->
              <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" Text="Category *"/>
                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control"/>
              </div>
                <!-- Academic Year -->
              <div class="form-group">
                <asp:Label runat="server" CssClass="form-label" Text="Academic Year"/>
                <asp:DropDownList ID="ddlAcademicYear" runat="server" CssClass="form-control"/>
              </div>
            </div>
              <!--Description-->
            <div class="form-group">
              <asp:Label runat="server" CssClass="form-label" Text="Description"/>
              <asp:TextBox 
    ID="txtDescription" 
    runat="server" 
    CssClass="form-control description-box"
    TextMode="MultiLine"
    Rows="2"
    placeholder="Optional description..."/>
            </div>

            <hr class="divider"/>

            <!-- Department & Access Control -->
            <div style="font-size:11.5px;font-weight:700;color:var(--blue-700);text-transform:uppercase;letter-spacing:.6px;margin-bottom:12px;">
              Department & Access Control
            </div>

            <div style="background:var(--white);border:1.5px solid var(--gray-200);border-radius:10px;overflow:hidden;">

              <!-- Header -->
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

                <!-- Programs Section -->
<div style="margin-top:18px;background:var(--white);border:1.5px solid var(--gray-200);border-radius:10px;overflow:hidden;">

    <!-- Header -->
    <div style="padding:9px 14px;
            background:var(--gray-50);
            border-bottom:1px solid var(--gray-200);
            display:flex;
            justify-content:space-between;
            align-items:center;">

    <asp:Label runat="server"
        style="font-size:11px;
               font-weight:700;
               color:var(--gray-500);"
        Text="SELECT PROGRAMS"/>

    <label style="display:flex;
                  align-items:center;
                  gap:5px;
                  font-size:12px;
                  color:var(--blue-600);
                  font-weight:600;
                  cursor:pointer;">

        <asp:CheckBox ID="chkAllPrograms"
            runat="server"
            onclick="toggleAllPrograms(this)"/>

        All Programs
    </label>

</div>


  


            

                <asp:UpdatePanel ID="upLiaison" runat="server" UpdateMode="Conditional">
                  <ContentTemplate>

                      <%-- ← Programs بتنحط هنا --%>
    <div style="display:flex;border-bottom:1px solid var(--gray-200);flex-wrap:wrap;">
        <asp:Repeater ID="repPrograms" runat="server">
            <ItemTemplate>
                <div id='program-<%# Eval("ProgramID") %>'
                     class="dept-item"
                     style="min-width:220px;"
                     onclick='toggleProgram(this,"<%# Eval("ProgramID") %>")'>
                    <div style="font-size:13px;font-weight:600;"><%# Eval("ProgramName") %></div>
                    <div style="font-size:11px;color:var(--gray-400);margin-top:4px;"><%# Eval("DeptName") %></div>
                </div>
            </ItemTemplate>
        </asp:Repeater>
    </div>
                                      <asp:Panel ID="pnlAccessSection" runat="server">

              <!-- Access List Header -->
              <div style="padding:9px 14px;background:var(--gray-50);border-bottom:1px solid var(--gray-200);display:flex;align-items:center;justify-content:space-between;">
                <asp:Label runat="server" style="font-size:11px;font-weight:700;color:var(--gray-500);" Text="ACCESS LIST"/>
              <asp:Button ID="btnAddPerson" runat="server" CssClass="btn btn-outline btn-sm"
    Text="+ Add Person"
                  OnClick="btnAddPerson_Click"
    OnClientClick="showAddPersonPopup(); return false;"
    CausesValidation="false"/>
              </div>
            <!--Access List-->
              <div id="access-list">
                <asp:Repeater ID="repAccessList" runat="server">
    <ItemTemplate>


        <div style="display:flex;
                    align-items:center;
                    gap:14px;
                    padding:11px 14px;
                    border-bottom:1px solid var(--gray-100);">

            <div style="flex:1;">

                <div style="font-size:13px;font-weight:600;">
                    <%# Eval("PersonName") %>
                </div>

                <div style="font-size:11px;color:var(--gray-400);">
                    <%# Eval("PersonRole") %>
                </div>

            </div>

            <asp:DropDownList ID="ddlAccess"
                runat="server"
                style="font-size:12.5px;
                       border:1.5px solid var(--gray-200);
                       border-radius:7px;
                       padding:5px 9px;">

                <asp:ListItem Value="View">View Only</asp:ListItem>
                <asp:ListItem Value="Download">View + Download</asp:ListItem>
                <asp:ListItem Value="Edit">Edit</asp:ListItem>
                <asp:ListItem Value="Full">Full Access</asp:ListItem>

            </asp:DropDownList>

            <label style="
                display:flex;
                align-items:center;
                gap:5px;
                font-size:12px;
                color:var(--gray-600);
                white-space:nowrap;">

                <input type="checkbox" />

                Notify

            </label>

        </div>

    </ItemTemplate>
</asp:Repeater>
                    <asp:Repeater ID="repLiaison" runat="server">
                      <ItemTemplate>
<div data-person-id="<%# Eval("UserID") %>" style="display:flex;align-items:center;gap:10px;padding:11px 14px;border-top:1px solid var(--gray-100);">                          <div style="flex:1;">
    <asp:HiddenField ID="hfLiaisonID" runat="server" Value='<%# Eval("UserID") %>'/>                        
    <div style="font-size:13px;font-weight:600;"><%# Eval("LiaisonName") %></div>
<div style="font-size:11px;color:var(--gray-400);"><%# Eval("LiaisonRole") %> &middot; <%# Eval("DeptCode") %></div>                          </div>
                       <asp:DropDownList ID="ddlLiaisonAccess" runat="server"
    style="font-size:12.5px;border:1.5px solid var(--gray-200);border-radius:7px;padding:5px 9px;">
    <asp:ListItem Value="View Only">View Only</asp:ListItem>
    <asp:ListItem Value="View + Download">View + Download</asp:ListItem>
    <asp:ListItem Value="Edit">Edit</asp:ListItem>
    <asp:ListItem Value="Full Access">Full Access</asp:ListItem>
</asp:DropDownList>

    <label style="
    display:flex;
    align-items:center;
    gap:5px;
    font-size:12px;
    color:var(--gray-600);
    white-space:nowrap;">
    <input type="checkbox" class="notify-checkbox"/>
    Notify
</label>

                            <button type="button" onclick="removePerson(this)"
    style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">&times;</button>
                        </div>
                      </ItemTemplate>
                      <FooterTemplate>
                        <asp:Panel ID="pnlNoDepts" runat="server" Visible='<%# repLiaison.Items.Count = 0 %>'>
                          <div style="padding:14px;font-size:12px;color:var(--gray-400);text-align:center;">
                            No departments selected yet.
                          </div>
                        </asp:Panel>
                      </FooterTemplate>
                    </asp:Repeater></asp:Panel>
                  </ContentTemplate>

   
 

                  
                </asp:UpdatePanel>

             
            </div>


                    <div id="manualAccessList"></div>
   

<asp:HiddenField ID="hfAccessListJSON" runat="server"/>
    </div> 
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
    OnTextChanged="txtPersonSearch_TextChanged" />







       <asp:UpdatePanel ID="upPersonSearch" runat="server" UpdateMode="Conditional">
  <ContentTemplate>

    <div style="border:1.5px solid var(--gray-200);
                border-radius:8px;
                overflow:hidden;
                max-height:200px;
                overflow-y:auto;">

        <asp:Repeater ID="repPersonList" runat="server">
            <ItemTemplate>
                <div class="person-item"
     onclick="selectPerson(this,'<%# Eval("PersonID") %>','<%# Eval("PersonName") %>','<%# Eval("PersonRole") %>','<%# Eval("DeptName") %>')">
    <div style="font-weight:600;"><%# Eval("PersonName") %></div>
<div style="font-size:11px;color:var(--gray-400);"><%# Eval("PersonRole") %> &middot; <%# Eval("DeptName") %></div>
                    </div>
                    </ItemTemplate>
        </asp:Repeater>

    </div>
</ContentTemplate>
 <Triggers>
    <asp:AsyncPostBackTrigger ControlID="txtPersonSearch" EventName="TextChanged" />
</Triggers>
</asp:UpdatePanel>

        <div style="display:flex;gap:8px;justify-content:flex-end;margin-top:14px;">
          <asp:Button ID="btnPopupCancel" runat="server" CssClass="btn btn-ghost btn-sm"
                      Text="Cancel"
                      OnClientClick="closePopup(); return false;"/>
       <button type="button" class="btn btn-primary btn-sm" onclick="addPersonToList()">Add</button>
        </div>
      </div>
    </div>
    <!-- Page Buttons -->
<div style="display:flex;gap:20px;justify-content:center;margin-top:20px;margin-bottom:20px;">

    <asp:Button ID="btnCancel" runat="server"
        CssClass="btn btn-ghost"
        Text="Cancel"
        CausesValidation="false"
        OnClick="btnCancel_Click"/>

<asp:Button ID="btnUpload" runat="server"
    CssClass="btn btn-primary"
    Text="Upload Document"
    OnClick="btnUpload_Click"
    CausesValidation="false"
    UseSubmitBehavior="true"

    OnClientClick="collectAllAccessLevels();"/>

    </div>
            
                </div> <!-- card-body -->

        </div> <!-- card -->
      </div> <!-- content-area -->

    </main>
  </div> <!-- app-layout -->
</div> <!-- page-dean-upload -->

</asp:Content>
