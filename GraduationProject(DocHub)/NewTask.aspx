<%@ Page Title="" Language="vb"   AutoEventWireup="true" MasterPageFile="~/CommonBar.Master" CodeBehind="NewTask.aspx.vb" Inherits="GraduationProject_DocHub_.NewTask" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=DM+Sans:wght@300;400;500;600;700&family=Playfair+Display:wght@600&display=swap" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    
  <style>

    :root{
        --border:#e2e8f0;
        --border-light:#eef2f7;
        --danger:#dc2626;
        --success:#16a34a;
        --shadow:0 2px 10px rgba(15,23,42,.04),0 10px 30px rgba(15,23,42,.06);
        --radius:18px;
        --gray-50:#f8fafc;
        --gray-100:#f1f5f9;
        --gray-200:#e2e8f0;
        --gray-300:#cbd5e1;
        --gray-400:#94a3b8;
        --gray-500:#64748b;
        --gray-600:#475569;
        --white:#ffffff;
        --shadow-lg:0 20px 45px rgba(15,23,42,.12);
    }
*{box-sizing:border-box;margin:0;padding:0;}
.page{display:block;min-height:100vh;}
.app-layout{display:flex;min-height:calc(100vh - 48px);}
.main-content{flex:1;background:var(--gray-50);overflow:auto;}
  body{font-family:'DM Sans',sans-serif;background:#e8eef5;color:var(--gray-900);}
 .dept-item{flex:1;padding:14px;text-align:center;cursor:pointer;border-right:1px solid var(--gray-100);border-bottom:3px solid transparent;transition:all .15s;}
 
 .person-item{padding:10px 14px;cursor:pointer;border-bottom:1px solid var(--gray-100);font-size:13px;}
 .person-item:hover{background:var(--blue-50);}
 .btn{display:inline-flex;align-items:center;gap:5px;padding:7px 16px;border-radius:8px;font-size:13px;font-family:'DM Sans',sans-serif;font-weight:600;cursor:pointer;border:none;transition:all .15s;}
 .btn-primary{background:var(--blue-600);color:#fff;}
 .btn-sm{padding:5px 11px;font-size:12px;}
.btn-outline{background:transparent;border:1.5px solid var(--blue-600);color:var(--blue-600);}
.divider{border:none;border-top:1px solid var(--gray-100);margin:16px 0;}
.btn-ghost{background:transparent;border:1.5px solid var(--gray-200);color:var(--gray-500);}
.card-body{padding:18px;}
.card{background:var(--white);border-radius:var(--radius-lg);box-shadow:var(--shadow-sm);border:1px solid var(--gray-200);overflow:hidden;}
.topbar{background:var(--white);border-bottom:1px solid var(--gray-200);padding:13px 26px;display:flex;align-items:center;justify-content:space-between;box-shadow:var(--shadow-sm);}
.topbar-title{font-size:16px;font-weight:700;color:var(--blue-900);}
.grid-3{display:grid;grid-template-columns:1fr 1fr 1fr;gap:14px;}
.formGroup{margin-bottom:16px;}
.form-label{display:block;font-size:12.5px;font-weight:600;color:var(--gray-700);margin-bottom:5px;}
.form-control{width:100%;padding:8px 12px;border-radius:8px;border:1.5px solid var(--gray-200);font-size:13px;font-family:'DM Sans',sans-serif;color:var(--gray-900);background:var(--white);outline:none;transition:border .15s;}
.errorText{font-size:11px;color:var(--danger);margin-top:1px;}
.Instruction-box{resize:none;height:90px;overflow-y:auto;  display:block; vertical-align:top;}
.Instruction-box::placeholder{
    line-height:normal;
    padding:4px 8px;
}
    /* POPUP */

    .popup{
        position:fixed;
        top:50%;
        left:50%;
        transform:translate(-50%,-50%);
        width:420px;
        max-width:95%;
        background:#fff;
        border-radius:18px;
        border:1px solid var(--border-light);
        box-shadow:0 20px 50px rgba(0,0,0,.12);
        padding:20px;
        z-index:9999;
    }

</style>
</asp:Content> 

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server"> 
    <script>
        function addPersonToList() {
            const id = document.getElementById('<%= hfSelectedPersonID.ClientID %>').value;
            const name = document.getElementById('<%= hfSelectedPerson.ClientID %>').value;
            const role = document.getElementById('<%= hfSelectedRole.ClientID %>').value;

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
            <div class="person-role" style="font-size:11px;color:var(--gray-400)">${role}</div>
        </div>
        <button type="button" onclick="removePerson(this)"
            style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">
            &times;</button>`;

            document.getElementById('manualAccessList').appendChild(div);
            updateAccessJSON();
            resetPopup(); // يمسح الاختيار بس ما يغلق
        }

        function resetPopup() {
            document.getElementById('<%= hfSelectedPerson.ClientID %>').value = '';
            document.getElementById('<%= hfSelectedPersonID.ClientID %>').value = '';
            document.getElementById('<%= hfSelectedRole.ClientID %>').value = '';
            document.querySelectorAll('.person-item').forEach(d => d.style.background = '');
        }

        function closePopup() {
            document.getElementById('addPersonPopup').style.display = 'none';
            document.getElementById('<%= txtPersonSearch.ClientID %>').value = '';
            resetPopup();
        }

        function removePerson(btn) {
            const item = btn.closest('[data-person-id]');
            const isManual = item.closest('#manualAccessList') !== null;

            if (!isManual) {
                // أضف الـ ID لقائمة المحذوفين
                const pid = item.getAttribute('data-person-id');
                const hf = document.getElementById('<%= hfRemovedPersons.ClientID %>');
                const current = hf.value ? hf.value.split(',') : [];
                if (!current.includes(pid)) current.push(pid);
                hf.value = current.join(',');
            }

            item.remove();
            if (isManual) updateAccessJSON();
            else updateLiaisonJSON();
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
            const val = Array.from(selected).join(',');
            document.getElementById('<%= hfSelectedDepts.ClientID %>').value = val;
            __doPostBack('<%= upLiaison.ClientID %>', val);
        }
        const selectedPrograms = new Set();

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
            __doPostBack('<%= upLiaison.ClientID %>', '');
        }
        function showAddPersonPopup() {
            document.getElementById('<%= hfSelectedPerson.ClientID %>').value = '';
            document.getElementById('<%= hfSelectedPersonID.ClientID %>').value = '';
    document.getElementById('<%= hfSelectedRole.ClientID %>').value = '';
    document.getElementById('addPersonPopup').style.display = 'flex';
           __doPostBack('<%= upPersonSearch.ClientID %>', '');
       }
      
        function selectPerson(el, id, name, role, dept) {
            document.querySelectorAll('.person-item').forEach(d => d.style.background = '');
            el.style.background = 'var(--blue-50)';
            document.getElementById('<%= hfSelectedPersonID.ClientID %>').value = id;
            document.getElementById('<%= hfSelectedPerson.ClientID %>').value = name;
            document.getElementById('<%= hfSelectedRole.ClientID %>').value = role + (dept ? ' · ' + dept : '');
    }

        function handleCategoryOfTask(val) {
            const targetDocDiv = document.getElementById('divTargetDoc');
            const taskLinkDiv = document.getElementById('divTaskLink');
            const categoryDiv = document.getElementById('divCategory');

            if (val === 'edit') {
                targetDocDiv.style.display = 'block';
                taskLinkDiv.style.display = 'none';
                categoryDiv.style.display = 'none';   // hide Category
            } else if (val === 'review') {
                targetDocDiv.style.display = 'none';
                taskLinkDiv.style.display = 'block';
                categoryDiv.style.display = 'block';
            } else {
                targetDocDiv.style.display = 'none';
                taskLinkDiv.style.display = 'none';
                categoryDiv.style.display = 'block';
            }
        }

        // للأشخاص المضافين يدوياً من الـ popup
        function updateAccessJSON() {
            const items = document.querySelectorAll('#manualAccessList [data-person-id]');
            const list = [];
            items.forEach(item => {
                list.push({
                    PersonID: item.getAttribute('data-person-id'),
                    PersonName: item.querySelector('.person-name').textContent.trim(),
                    PersonRole: item.querySelector('.person-role').textContent.trim(),
                    AccessLevel: 'View'
                });
            });
            document.getElementById('<%= hfAccessListJSON.ClientID %>').value = JSON.stringify(list);
   }
             // للأشخاص من الـ repeater (liaison)
        function updateLiaisonJSON() {
            const list = [];

            // كل data-person-id موجود بس مش جوا manualAccessList
            document.querySelectorAll('[data-person-id]').forEach(item => {
                if (!item.closest('#manualAccessList')) {
                    list.push({
                        PersonID: item.getAttribute('data-person-id'),
                        AccessLevel: 'View'
                    });
                }
            });

            document.getElementById('<%= hfLiaisonListJSON.ClientID %>').value = JSON.stringify(list);
}

        function restoreSelection(hfClientID, prefix, set) {
            const val = document.getElementById(hfClientID).value;
            if (!val) return;
            val.split(',').forEach(id => {
                const el = document.getElementById(prefix + id);
                if (!el) return;
                set.add(id);
                el.style.borderBottom = '3px solid #16a34a';
                el.style.background = '#f0fdf4';
            });
        }

        function pageLoad() {
            restoreSelection('<%= hfSelectedDepts.ClientID %>', 'dept-', selected);
            restoreSelection('<%= hfSelectedPrograms.ClientID %>', 'program-', selectedPrograms);

            const json = document.getElementById('<%= hfAccessListJSON.ClientID %>').value;
    if (json && json !== '[]') {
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
                        <div class="person-role" style="font-size:11px;color:var(--gray-400)">${item.PersonRole}</div>
                    </div>
                    <button type="button" onclick="removePerson(this)"
                        style="background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">
                        &times;</button>`;
                container.appendChild(div);
            });
        } catch(e) {}
            }
            // أول شي اظهر كل الأشخاص الجدد
            document.querySelectorAll('[data-person-id]').forEach(item => {
                if (!item.closest('#manualAccessList')) {
                    item.style.display = 'flex';
                }
            });

            // بعدين اخفي بس اللي اتحذف فعلاً
            const liaisonJSON = document.getElementById('<%= hfLiaisonListJSON.ClientID %>').value;
            if (liaisonJSON && liaisonJSON !== '[]' && liaisonJSON !== '') {
                try {
                    const removed = JSON.parse(liaisonJSON);
                    // hfLiaisonListJSON فيه اللي اتبقى مو اللي اتحذف
                    // لو pid مو موجود في الـ JSON يعني اتحذف
                    const allItems = document.querySelectorAll('[data-person-id]');
                    const keptIDs = JSON.parse(liaisonJSON).map(x => x.PersonID.toString());
                    allItems.forEach(item => {
                        if (!item.closest('#manualAccessList')) {
                            const pid = item.getAttribute('data-person-id');
                            if (!keptIDs.includes(pid)) {
                                item.style.display = 'none';
                            }
                        }
                    });
                } catch (e) { }
            }
            updateLiaisonJSON();
        }

                  

        function filterDocs(term) {
            const items = document.querySelectorAll('.doc-item');
            items.forEach(item => {
                const name = item.getAttribute('data-name') || '';
                item.style.display = name.includes(term.toLowerCase()) ? '' : 'none';
            });
        }

        function selectDoc(el, id, name) {
            // highlight selected
            document.querySelectorAll('.doc-item').forEach(i => i.style.background = '');
            el.style.background = 'var(--primary-light, #eef2ff)';

            document.getElementById('<%= hfSelectedDocID.ClientID %>').value = id;
            document.getElementById('<%= hfSelectedDocName.ClientID %>').value = name;
            document.getElementById('txtDocFilter').value = name;
        }


    </script>
    <asp:ScriptManager ID="ScriptManager1" runat="server"/>
    <asp:HiddenField ID="hfSelectedPersonID" runat="server"/>
    <asp:HiddenField ID="hfSelectedPerson" runat="server"/>
    <asp:HiddenField ID="hfSelectedRole" runat="server"/>
    <asp:HiddenField ID="hfSelectedDepts" runat="server"/>
    <asp:HiddenField ID="hfSelectedPrograms" runat="server"/>
    <asp:HiddenField ID="hfLiaisonListJSON" runat="server"/>
    <asp:HiddenField ID="hfRemovedPersons" runat="server"/>

 <div id="page-dean-upload" class="page">
  <div class="app-layout">
    <main class="main-content">
      <div class="content-area" style="max-width:100%;">
    <!-- page Title--> 
    <div class="topbar"> 
            <div class="topbar-title">New Task</div>
    </div>
    <div class="card">
     <div class="card-body">

        <!-- Form --> 
        <div class="grid-3"> 
            <div class="formGroup"> 
                <asp:Label runat="server" CssClass="form-label" Text="Requested Task Name"/>
                <asp:TextBox ID="txtName" runat="server" CssClass="form-control" placeholder="Enter the name of the required task"/>
            </div> 
    
            <%-- Category of Task FIRST --%>
            <div class="formGroup"> 
                <asp:Label runat="server" CssClass="form-label" Text="Category of Task"/>
                <asp:DropDownList ID="ddlCategoryOfTask" runat="server" CssClass="form-control" AutoPostBack="true" 
                    OnSelectedIndexChanged="ddlCategoryOfTask_SelectedIndexChanged"  
                    onchange="handleCategoryOfTask(this.value)"/> 
            </div>

            <%-- Category SECOND (hidden when Edit is selected) --%>
            <div class="formGroup" id="divCategory"> 
                <asp:Label runat="server" CssClass="form-label" Text="Category"/>
                <asp:DropDownList ID="CategoryList" runat="server" CssClass="form-control"/> 
            </div>
        </div>
        
       <div class="grid-3">
    
    <%-- العمود الأول: Document to Edit (يظهر/يختفي) --%>
    <div class="formGroup" id="divTargetDoc" style="display:none; font-size:12px;">
        <asp:Label runat="server" CssClass="form-label" Text="Document to Edit"/>

        <div style="border-bottom:1.5px solid var(--gray-200);display:flex;align-items:center;padding:0 10px;background:var(--white);">
          <i class="ti ti-search" style="font-size:14px;color:var(--gray-400);margin-right:6px;"></i>
          <input type="text" id="txtDocFilter" 
           placeholder="Search document..."
           onkeyup="filterDocs(this.value)"
           onkeydown="if(event.key==='Enter') event.preventDefault();"
           style="width:100%;padding:7px 0;font-size:12px;
                  border:none;outline:none;
                  background:transparent;
                  font-family:'DM Sans',sans-serif;
                  color:var(--gray-900);"/>
        </div>

        <asp:HiddenField ID="hfSelectedDocID" runat="server"/>
        <asp:HiddenField ID="hfSelectedDocName" runat="server"/>
        <div id="docSearchResults" style="border:1.5px solid var(--gray-200);border-radius:8px; max-height:150px; overflow-y:auto;">
            <asp:Repeater ID="repDocList" runat="server">
                 <ItemTemplate>
                     <div class="doc-item"
                          data-name="<%# Eval("DocumentName").ToString().ToLower() %>"
                          onclick="selectDoc(this,'<%# Eval("DocumentID") %>','<%# Eval("DocumentName") %>')"
                           style="padding:7px 12px;cursor:pointer;border-bottom:1px solid var(--gray-100);">
                     <div style="font-weight:600;"><%# Eval("DocumentName") %></div>
                     <div style="font-size:11px;color:var(--gray-400);">
                      <%# Eval("UploadDate") %>
                      </div>
                      </div>
                 </ItemTemplate>
            </asp:Repeater>
        </div>
    </div>

    <%-- العمود الثاني: Deadline --%>
    <div class="formGroup">
        <asp:Label ID="DeadLineDate" CssClass="form-label" runat="server" Text="Deadline"/>
        <asp:TextBox ID="txtDate" runat="server" TextMode="Date" CssClass="form-control"/>
        </div>

    <%-- العمود الثالث: Reminder --%>
    <div class="formGroup">
        <asp:Label runat="server" CssClass="form-label" Text="Send Reminder Every"/>
        <div style="display:flex;gap:8px;align-items:center;">
            <asp:TextBox ID="txtEvery" runat="server" CssClass="form-control"
                style="width:70px;flex-shrink:0;"/>
            <asp:DropDownList ID="ddlReminderPeriod" runat="server" CssClass="form-control"
                style="flex:1;"/>
        </div>
        
    </div>

</div>

        <!--Instruction-->
            <div class="formGroup"> 
                <asp:Label  runat="server" CssClass="form-label" Text="Instruction"></asp:Label> 
                <asp:TextBox ID="txtInstruction" runat="server" CssClass="form-control Instruction-box"   TextMode="MultiLine" Rows="2"  placeholder="Add instructions for the assignees ..."></asp:TextBox> 
               
            </div> 
        <!--Link-->
            <div class="formGroup" id="divTaskLink" style="display:none;">
                <asp:Label runat="server"  CssClass="form-label" Text="Task Link"></asp:Label> 
                <asp:TextBox ID="link" runat="server" CssClass="form-control " placeholder="Enter the Link"></asp:TextBox> 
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
                   <div id='dept-<%# Eval("DeptCode") %>'
                        onclick='toggleDept(this,"<%# Eval("DeptCode") %>")'
                       class="dept-item">
                   <div style="font-size:13px;font-weight:600;"><%# Eval("DeptName") %></div>
                  </div>
                  </ItemTemplate>
               </asp:Repeater>
              </div>

              
              
            <!--Access List-->
              <div id="access-list">
                <asp:Repeater ID="repAccessList" runat="server">
                    <ItemTemplate>

                    <div style="display:flex; align-items:center; gap:14px; padding:11px 14px;
                    border-bottom:1px solid var(--gray-100);">

                     <div style="flex:1;">

                       <div style="font-size:13px;font-weight:600;">
                        <%# Eval("PersonName") %>
                       </div>

                       <div style="font-size:11px;color:var(--gray-400);">
                       <%# Eval("PersonRole") %>
                       </div>

                     </div>

                  </div>

                </ItemTemplate>
              </asp:Repeater>

                <asp:UpdatePanel ID="upLiaison" runat="server" UpdateMode="Conditional">
                    <ContentTemplate>
                     <div style="margin-top:18px;background:var(--white);border:1.5px solid var(--gray-200);border-radius:10px;overflow:hidden;">

                      <!-- Header -->
                     <div style="padding:9px 14px;
                          background:var(--gray-50);
                          border-bottom:1px solid var(--gray-200);
                          display:flex;
                          justify-content:space-between;
                          align-items:center;">

                      <asp:Label runat="server" style="font-size:11px; font-weight:700; color:var(--gray-500);" Text="SELECT PROGRAMS"/>

                    <label style="display:flex; align-items:center;  gap:5px; font-size:12px; color:var(--blue-600); font-weight:600; cursor:pointer;">

                   <asp:CheckBox ID="chkAllPrograms"  runat="server" onclick="toggleAllPrograms(this)"/>

                       All Programs
                   </label>

                    </div>
     <!-- Programs -->
                <div style="display:flex;border-bottom:1px solid var(--gray-200);flex-wrap:wrap;">


                  <asp:Repeater ID="repPrograms" runat="server">

                    <ItemTemplate>

                <div id='program-<%# Eval("ProgramCode") %>' class="dept-item" style="min-width:220px;" onclick='toggleProgram(this,"<%# Eval("ProgramCode") %>")'>            

                    <div style="font-size:13px;font-weight:600;">
                        <%# Eval("ProgramName") %>
                    </div>

                    <div style="font-size:11px;color:var(--gray-400);margin-top:4px;">
                        <%# Eval("DeptCode") %>
                    </div>

                </div>

            </ItemTemplate>

        </asp:Repeater>

    </div>

</div>
                <!-- Access List Header -->
         <div style="padding:9px 14px;background:var(--gray-50);border-bottom:1px solid var(--gray-200);display:flex;align-items:center;justify-content:space-between;">
            <asp:Label runat="server" style="font-size:11px;font-weight:700;color:var(--gray-500);" Text="ACCESS LIST"/>
<asp:Button ID="btnAddPerson" runat="server" CssClass="btn btn-outline btn-sm"
    Text="+ Add Person"
    OnClick="btnAddPerson_Click"
    OnClientClick="showAddPersonPopup(); return false;"
 
    CausesValidation="false"/>          </div>
                    <asp:Repeater ID="repLiaison" runat="server">
                      <ItemTemplate>
                       <div data-person-id="<%# Eval("UserID") %>" style="display:flex;align-items:center;gap:10px;padding:11px 14px;border-top:1px solid var(--gray-100);">                          <div style="flex:1;">
                       <asp:HiddenField ID="hfLiaisonID" runat="server" Value='<%# Eval("UserID") %>'/>                        
                        <div style="font-size:13px;font-weight:600;"><%# Eval("LiaisonName") %></div>
                            <div style="font-size:11px;color:var(--gray-400);"><%# Eval("LiaisonRole") %> · <%# Eval("DeptCode") %></div>
                          </div>
                        

                            <button type="button" onclick="removePerson(this)"
                                    style="margin-left:auto;background:none;border:none;cursor:pointer;color:var(--danger);font-size:16px;padding:0 5px;">&times;</button>
                        </div>
                      </ItemTemplate>
                      <FooterTemplate>
                        <asp:Panel ID="pnlNoDepts" runat="server" Visible='<%# repLiaison.Items.Count = 0 %>'>
                          <div style="padding:14px;font-size:12px;color:var(--gray-400);text-align:center;">
                            No departments selected yet.
                          </div>
                        </asp:Panel>
                      </FooterTemplate>
                    </asp:Repeater>
                  </ContentTemplate>
                </asp:UpdatePanel>

              </div>
            </div>

          <div id="manualAccessList"></div>
          <asp:HiddenField ID="hfAccessListJSON" runat="server"/>

          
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
    onkeyup="searchPersons(this.value)" />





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
                    <div style="font-size:11px;color:var(--gray-400);"><%# Eval("PersonRole") %> . <%# Eval("DeptName") %></div>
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
              <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-ghost" Text="Cancel" CausesValidation="false"/>                       
            <%--tasnim--%>
            <asp:Button ID="btnSend" runat="server" CssClass="btn btn-primary" Text="Send Task"
                OnClientClick="updateAccessJSON(); updateLiaisonJSON();"/>

            </div>
         </div>
        </div>
        </div>
        </main>
      </div>
     </div>
</asp:Content>