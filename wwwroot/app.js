(function frontend() {
    "use strict";
    const $ = selector => document.querySelector(selector);
    const app = $("#app"), dialog = $("#editor");
    const esc = value => String(value ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
    const label = s => s.replace(/([a-z])([A-Z])/g, "$1 $2").replace(/^./, x => x.toUpperCase()).replace("Id", "ID");
    const fields = {
        customers: "customerName email phone companyName address city state status notes",
        leads: "leadName email phone companyName source status priority expectedValue notes",
        opportunities: "opportunityName customerId leadId amount probability expectedCloseDate stage",
        "follow-ups": "subject customerId leadId opportunityId followUpDate followUpType status remarks",
        activities: "subject customerId leadId opportunityId activityType description activityDate status"
    };
    const titles = { dashboard: "Dashboard", customers: "Customers", leads: "Leads", opportunities: "Opportunities", "follow-ups": "Follow-ups", activities: "Activities", reports: "Reports", users: "Users & roles", audit: "Audit log" };
    const singular = { customers: "customer", leads: "lead", opportunities: "opportunity", "follow-ups": "follow-up", activities: "activity" };
    const options = { priority: ["Normal", "High", "Low"], stage: ["Qualification", "Proposal", "Negotiation", "Won", "Lost"], followUpType: ["Call", "Meeting", "Email", "Task"], activityType: ["Call", "Meeting", "Email", "Task"], customers: ["Active", "Inactive"], leads: ["New", "Contacted", "Qualified", "Unqualified", "Lost", "Converted"], "follow-ups": ["Planned", "Completed", "Missed", "Cancelled"], activities: ["Planned", "Completed", "Cancelled"] };
    const refs = { customerId: "customers", leadId: "leads", opportunityId: "opportunities" };
    const headings = { customers: ["customerName", "companyName", "email", "status"], leads: ["leadName", "companyName", "priority", "status"], opportunities: ["opportunityName", "amount", "probability", "stage"], "follow-ups": ["subject", "followUpDate", "followUpType", "status"], activities: ["subject", "activityDate", "activityType", "status"] };
    const portals = {
        Admin: { name: "Admin", url: "/admin-login.html", description: "Manage users, roles, CRM records and audit logs.", icon: "A" },
        SalesExecutive: { name: "Sales Executive", url: "/sales-login.html", description: "Manage your customers, leads, opportunities and follow-ups.", icon: "S" },
        Manager: { name: "Manager", url: "/manager-login.html", description: "Monitor your team, pipeline, assignments and reports.", icon: "M" }
    };
    const portalRole = document.body.dataset.portal;
    const portal = portals[portalRole];
    let user, owners = [], charts = [], generation = 0, noticeTimer;
    const today = () => new Date().toISOString().slice(0, 10);
    function note(s) { $("#notice").textContent = s; clearTimeout(noticeTimer); noticeTimer = setTimeout(() => $("#notice").textContent = "", 5000) }
    async function api(path, method = "GET", body) {
        const headers = {};
        if (method !== "GET") { headers["X-CSRF-TOKEN"] = (await api("auth/csrf")).token; headers["Content-Type"] = "application/json" }
        const response = await fetch("/api/" + path, { method, headers, credentials: "same-origin", body: body === undefined ? undefined : JSON.stringify(body) });
        if (response.status === 204) return;
        const text = await response.text(); let result; try { result = JSON.parse(text) } catch { result = text }
        if (!response.ok) {
            if (response.status === 401 && user && path !== "auth/login") { clearSession(); if (portal) auth(false); else chooser() }
            const details = Array.isArray(result) ? result.map(x => x.description) : result?.errors ? Object.values(result.errors).flat() : [];
            throw Error(details.join("\n") || (typeof result === "string" && !result.startsWith("<") && result) || ({ 401: path === "auth/login" ? "Unable to sign in to this portal. Check your email, password and assigned role, or contact your administrator if locked out." : "Please check your login details and sign in.", 403: "Access denied.", 409: "This record conflicts with another record." }[response.status]) || "Request failed (" + response.status + ")");
        } return result;
    }
    const brand = '<div class="brand"><span class="mark">A</span>AcxiomCRM</div>';
    function clearSession() {
        user = null; owners = []; ++generation;
        if (dialog.open) dialog.close();
        charts.forEach(c => c.destroy()); charts = [];
    }
    const currentPortal = () => Object.keys(portals).find(role => user?.roles.includes(role));
    function chooser() {
        const role = currentPortal();
        app.innerHTML = `<section class="portal-home">${brand}<p class="eyebrow">Customer relationship management</p><h1>Choose your workspace</h1><p class="muted">Select the portal assigned to your account.</p>${role ? `<p class="session-info">Signed in as ${esc(user.email)}. <a href="${portals[role].url}#dashboard">Continue to your dashboard</a>.</p>` : ""}<div class="portal-grid">${Object.entries(portals).map(([key, p]) => `<a class="portal-card" href="${p.url}"><span class="portal-icon ${key}">${p.icon}</span><h2>${p.name} Portal</h2><p>${p.description}</p><span class="portal-link">Open portal →</span></a>`).join("")}</div></section>`;
    }
    function wrongPortal() {
        const role = currentPortal();
        app.innerHTML = `<section class="login">${brand}<p class="eyebrow">${portal.name} portal</p><h1>Switch account</h1><p>You are signed in as <strong>${esc(user.email)}</strong> (${esc(role ? portals[role].name : "another role")}). Sign out before using this portal with a different account.</p>${role ? `<a class="portal-link" href="${portals[role].url}#dashboard">Continue to my dashboard →</a>` : ""}<button id="logout" class="primary full-button">Sign out and switch account</button><a class="back-link" href="/">← All portals</a></section>`;
        $("#logout").onclick = logout;
    }
    async function logout() {
        try { await api("auth/logout", "POST", {}); clearSession(); history.replaceState(null, "", location.pathname); if (portal) auth(false); else chooser() }
        catch (e) { note(e.message) }
    }
    function auth(register = false, message = "") {
        if (!portal) { chooser(); return }
        register = register && portalRole === "SalesExecutive";
        app.innerHTML = `<section class="login role-login ${portalRole}">${brand}<a class="back-link" href="/">← All portals</a><p class="eyebrow">${portal.name} portal</p><h1>${register ? "Create sales account" : portal.name + " login"}</h1><p class="muted">${portal.description}</p><form><label>Email<input type="email" name="email" autocomplete="username" required></label><label>Password<span class="password-wrap"><input type="password" name="password" autocomplete="${register ? "new-password" : "current-password"}" required ${register ? 'minlength="8"' : ''}><button type="button" id="show-password" aria-pressed="false">Show</button></span></label>${register ? '<small>Use at least eight characters including uppercase, lowercase, a number and a symbol.</small>' : ""}<p class="error" role="alert"></p><button class="primary" type="submit">${register ? "Create account" : "Sign in"}</button></form>${portalRole === "SalesExecutive" ? `<button id="switch" class="full-button">${register ? "Back to sign in" : "Create a sales account"}</button>` : `<p class="access-help">${portalRole === "Manager" ? "Manager access is assigned by an administrator. Contact your Admin to activate your Manager role." : "Admin accounts are provisioned by the system administrator. Public registration is not available."}</p>`}</section>`;
        if (message) $(".error").textContent = message;
        if ($("#switch")) $("#switch").onclick = () => auth(!register);
        $("#show-password").onclick = e => { const input = $("input[name=password]"); const visible = input.type === "password"; input.type = visible ? "text" : "password"; e.currentTarget.textContent = visible ? "Hide" : "Show"; e.currentTarget.setAttribute("aria-pressed", String(visible)) };
        $(".login form").onsubmit = async e => {
            e.preventDefault(); const form = e.target, btn = form.querySelector('button[type="submit"]'); btn.disabled = true;
            form.querySelector(".error").textContent = "";
            let registered = false;
            try {
                const body = Object.fromEntries(new FormData(form));
                if (register) { await api("auth/register", "POST", body); registered = true }
                await api("auth/login", "POST", { ...body, role: portalRole });
                history.replaceState(null, "", "#dashboard"); await start();
            } catch (err) { if (registered) auth(false, "Account created. Please sign in. " + err.message); else form.querySelector(".error").textContent = err.message }
            finally { btn.disabled = false }
        };
    }
    async function start() {
        try { user = await api("auth/me") } catch (err) {
            clearSession(); if (portal) auth(false); else chooser();
            if (!err.message.includes("sign in")) note(err.message); return;
        }
        if (!portal) { chooser(); return }
        if (!user.roles.includes(portalRole)) { wrongPortal(); return }
        try { owners = await api("assignees"); await render() }
        catch (err) { note(err.message); if (user) { app.innerHTML = `<section class="login">${brand}<h1>Unable to load workspace</h1><p>${esc(err.message)}</p><button id="retry">Retry</button><button id="logout">Sign out</button></section>`; $("#retry").onclick = start; $("#logout").onclick = logout } }
    }
    function allowed() { return Object.keys(titles).filter(k => !["users", "audit"].includes(k) || user.roles.includes("Admin")) }
    async function render() {
        if (!user || !portal || !user.roles.includes(portalRole)) return;
        const gen = ++generation, k = location.hash.slice(1) || "dashboard"; if (!allowed().includes(k)) { location.hash = "dashboard"; return }
        if (dialog.open) dialog.close(); charts.forEach(c => c.destroy()); charts = [];
        app.innerHTML = `<aside>${brand}<div class="workspace-label">${portal.name} workspace</div><nav>${allowed().map(x => `<a href="#${x}" class="${x === k ? "active" : ""}">${titles[x]}</a>`).join("")}</nav><div class="account">${esc(user.email)}<br>${esc(portal.name)}<br><a class="all-portals" href="/">All portals</a><br><button id="logout">Sign out</button></div></aside><main><div class="top"><h1>${k === "dashboard" ? portal.name + " Dashboard" : titles[k]}</h1><div id="primary"></div></div><section id="content" aria-live="polite">Loading…</section></main>`;
        $("#logout").onclick = logout;
        const content = $("#content"); try {
            if (fields[k]) await listing(k, content); else if (k === "dashboard" || k === "reports") await dashboard(content, k === "reports", gen); else await admin(content, k);
        } catch (e) { content.textContent = e.message }
    }
    function table(cols, rows, actions) {
        const head = cols.map(c => `<th>${esc(label(c))}</th>`).join("");
        return `<div class="panel"><table><thead><tr>${head}${actions ? "<th>Actions</th>" : ""}</tr></thead><tbody>${rows.map(r => `<tr>${cols.map(c => `<td>${esc(r[c] ?? "—")}</td>`).join("")}${actions ? `<td>${actions(r)}</td>` : ""}</tr>`).join("")}</tbody></table>${rows.length ? "" : '<p class="muted">No matching records.</p>'}</div>`;
    }
    const option = (value, text, selected) => `<option value="${esc(value)}" ${value === selected ? "selected" : ""}>${esc(text)}</option>`;
    async function listing(k, content) {
        const stateOptions = options[k] || options.stage;
        content.innerHTML = `<form class="tools"><input name="q" aria-label="Search records" placeholder="Search ${titles[k].toLowerCase()}"><select name="status" aria-label="Status"><option value="">All stages / statuses</option>${stateOptions.map(x => option(x, x)).join("")}</select><select name="assignedTo" aria-label="Assigned user"><option value="">All assignees</option>${owners.map(x => option(x.id, x.email)).join("")}</select>${["activities", "follow-ups"].includes(k) ? '<label>From<input type="date" name="from"></label><label>Through<input type="date" name="to"></label>' : ""}<button>Apply filters</button></form><div class="results"></div>`;
        let page = 1, seq = 0; const form = content.querySelector("form"), out = content.querySelector(".results");
        async function load() {
            const n = ++seq, params = new URLSearchParams(); for (const [key, value] of new FormData(form)) if (value) params.set(key, value); params.set("page", page); params.set("size", 20);
            const data = await api(k + "?" + params); if (n !== seq) return;
            if (page > 1 && !data.items.length) { page--; return load() }
            out.innerHTML = table(headings[k], data.items, r => `<button data-id="${esc(r.id)}">View / edit</button>`) + `<div class="pager"><button id="prev" ${page === 1 ? "disabled" : ""}>Previous</button> Page ${page} of ${Math.max(1, Math.ceil(data.total / 20))} <button id="next" ${page * 20 >= data.total ? "disabled" : ""}>Next</button></div>`;
            out.querySelectorAll("[data-id]").forEach(b => b.onclick = () => editor(k, data.items.find(x => x.id === b.dataset.id), load).catch(e => note(e.message)));
            out.querySelector("#prev").onclick = () => { page--; load().catch(e => note(e.message)) }; out.querySelector("#next").onclick = () => { page++; load().catch(e => note(e.message)) };
        }
        $("#primary").innerHTML = `<button class="primary">Add ${singular[k]}</button>`; $("#primary button").onclick = () => editor(k, {}, load).catch(e => note(e.message));
        form.onsubmit = e => { e.preventDefault(); page = 1; load().catch(e => note(e.message)) }; await load();
    }
    async function choices(k) { let page = 1, rows = []; while (true) { const data = await api(k + "?size=200&page=" + page++); rows.push(...data.items); if (rows.length >= data.total || !data.items.length) return rows } }
    async function editor(k, row, refresh) {
        const gen = generation; const names = [...fields[k].split(" "), "assignedTo"];
        const links = {}; await Promise.all(names.filter(n => refs[n]).map(async n => links[n] = await choices(refs[n]))); if (gen !== generation) return;
        function control(n) {
            let val = row[n] ?? "", list = options[n] || (n === "status" && options[k]);
            if (n === "status" && k === "leads") { const transitions = { New: ["New", "Contacted", "Lost", "Unqualified"], Contacted: ["Contacted", "Qualified", "Lost", "Unqualified"], Qualified: ["Qualified", "Lost"] }; list = row.id ? (transitions[val] || [val]) : ["New"] }
            if (refs[n] || n === "assignedTo") { const items = refs[n] ? links[n].map(x => [x.id, x[headings[refs[n]][0]]]) : owners.map(x => [x.id, x.email]); return `<select name="${n}">${refs[n] ? option("", "Select a record") : ""}${items.map(([id, title]) => option(id, title, val || (n === "assignedTo" ? user.id : ""))).join("")}</select>` }
            if (list) return `<select name="${n}">${list.map(x => option(x, x, val)).join("")}</select>`;
            if (["notes", "remarks", "description"].includes(n)) return `<textarea name="${n}" maxlength="2000">${esc(val)}</textarea>`;
            const date = n.endsWith("Date"), number = ["amount", "expectedValue", "probability"].includes(n);
            const required = date || number || n.endsWith("Name") && n !== "companyName" || ["phone", "email", "subject"].includes(n);
            const attrs = n === "phone" ? 'pattern="[+]?[0-9]{7,15}" title="7 to 15 digits, with an optional leading +"' : n === "probability" ? 'min="0" max="100" step="1"' : number ? `min="${n === "amount" ? 0.01 : 0}" step=".01" max="999999999999.99"` : `maxlength="${n === "email" ? 254 : required ? 150 : 250}"`;
            return `<input name="${n}" type="${date ? "date" : number ? "number" : n === "email" ? "email" : n === "phone" ? "tel" : "text"}" ${attrs} ${required ? "required" : ""} value="${esc(val === "" && n === "expectedValue" ? 0 : val)}">`;
        }
        const body = $("#dialogBody"); body.innerHTML = `<h2>${row.id ? "Edit" : "New"} ${singular[k]}</h2><form><div class="fields">${names.map(n => `<label>${label(n.replace(/Id$/, ""))}${control(n)}</label>`).join("")}</div><p class="error" role="alert"></p><div class="actions"><button type="button" data-close>Cancel</button>${row.id ? '<button type="button" data-delete>Delete</button>' : ""}${k === "leads" && row.status === "Qualified" ? '<button type="button" data-convert>Convert to customer</button>' : ""}<button class="primary">Save</button></div></form>`;
        dialog.showModal(); const form = body.querySelector("form");
        function dates() { if (k === "opportunities") form.elements.expectedCloseDate.min = ["Won", "Lost"].includes(form.elements.stage.value) ? "" : today(); if (k === "follow-ups") form.elements.followUpDate.min = form.elements.status.value === "Planned" ? today() : "" }
        dates(); form.onchange = dates; body.querySelector("[data-close]").onclick = () => dialog.close();
        async function write(path, method, values) { const buttons = [...form.querySelectorAll("button")]; buttons.forEach(b => b.disabled = true); try { await api(path, method, values); dialog.close(); await refresh(); note("Changes saved.") } catch (e) { body.querySelector(".error").textContent = e.message } finally { buttons.forEach(b => b.disabled = false) } }
        form.onsubmit = e => {
            e.preventDefault(); const values = Object.fromEntries(new FormData(form)); for (const n of names) { if (refs[n] && !values[n]) values[n] = null; if (["amount", "probability", "expectedValue"].includes(n)) values[n] = Number(values[n]) }
            if (names.some(n => refs[n]) && !names.some(n => refs[n] && values[n])) { body.querySelector(".error").textContent = "Select a related CRM record."; return }
            write(k + (row.id ? "/" + row.id : ""), row.id ? "PUT" : "POST", values)
        };
        if (row.id) body.querySelector("[data-delete]").onclick = () => { if (confirm("Delete this record?")) write(k + "/" + row.id, "DELETE") };
        const convert = body.querySelector("[data-convert]"); if (convert) convert.onclick = () => { if (confirm("Create a customer from the saved lead?")) write(k + "/" + row.id + "/convert", "POST", {}) };
    }
    async function dashboard(content, reports, gen) {
        content.innerHTML = '<form class="tools"><label>From<input name="from" type="date"></label><label>Through<input name="to" type="date"></label><button>Apply dates</button></form><div class="summary"></div>'; const form = content.querySelector("form"), out = content.querySelector(".summary"); let seq = 0;
        async function load() {
            const n = ++seq, p = new URLSearchParams(); if (form.from.value) p.set("from", form.from.value); if (form.to.value) { const end = new Date(form.to.value + "T00:00:00Z"); end.setUTCDate(end.getUTCDate() + 1); p.set("to", end.toISOString()) }
            const d = await api((reports ? "reports/pipeline" : "dashboard") + "?" + p); if (gen !== generation || n !== seq) return; charts.forEach(x => x.destroy()); charts = [];
            const metrics = ["totalPipelineValue", "openOpportunities", "openLeads", "pendingFollowUps", "totalCustomers", "totalLeads", "totalOpportunities", "wonOpportunities", "lostOpportunities"];
            out.innerHTML = `<div class="cards">${metrics.map(m => `<div class="tile">${label(m)}<strong>${Number(d[m]).toLocaleString()}</strong></div>`).join("")}</div><div class="charts"></div>`;
            for (const [key, title] of [["opportunityPipeline", "Opportunity pipeline"], ["leadStatus", "Lead status"], ["monthlySales", "Monthly sales"]]) {
                const panel = document.createElement("section"); panel.className = "panel"; out.querySelector(".charts").append(panel); panel.innerHTML = `<h2>${title}</h2>`;
                const rows = [...d[key]]; if (key === "monthlySales") rows.sort((a, b) => a.year - b.year || a.month - b.month);
                if (!rows.length) { panel.insertAdjacentHTML("beforeend", '<p class="muted">No records in this period.</p>'); continue }
                const labels = rows.map(r => r.label || r.year + "-" + String(r.month).padStart(2, "0")), values = rows.map(r => key === "leadStatus" ? r.count : r.amount);
                if (window.Chart) { panel.insertAdjacentHTML("beforeend", '<div class="plot"><canvas></canvas></div>'); charts.push(new Chart(panel.querySelector("canvas"), { type: "bar", data: { labels, datasets: [{ label: key === "leadStatus" ? "Leads" : "Amount", data: values, backgroundColor: "#39765e", borderRadius: 4 }] }, options: { maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { y: { beginAtZero: true } } } })) }
                else panel.insertAdjacentHTML("beforeend", table(["label", "value"], labels.map((s, i) => ({ label: s, value: values[i] }))));
            }
            if (reports && user && !user.roles.includes("SalesExecutive")) { const records = await api("reports/user-activity"); if (gen === generation && n === seq) out.insertAdjacentHTML("beforeend", "<h2>User activity · all time</h2>" + table(["user", "action", "count"], records.map(r => ({ ...r, user: owners.find(o => o.id === r.userId)?.email || r.userId })))) }
        }
        form.onsubmit = e => { e.preventDefault(); load().catch(e => note(e.message)) }; await load();
    }
    async function admin(content, k) {
        if (k === "audit") { let page = 1; async function load() { const rows = await api("reports/audit?page=" + page); content.innerHTML = table(["createdDate", "action", "entityName", "recordId", "userId", "oldValue", "newValue"], rows) + `<div class="pager"><button data-back ${page === 1 ? "disabled" : ""}>Previous</button> Page ${page} <button data-next ${rows.length < 100 ? "disabled" : ""}>Next</button></div>`; content.querySelector("[data-back]").onclick = () => { page--; load().catch(e => note(e.message)) }; content.querySelector("[data-next]").onclick = () => { page++; load().catch(e => note(e.message)) } } await load(); return }
        const rows = await api("users"); content.innerHTML = table(["email", "role", "active", "manager"], rows.map(r => ({ ...r, manager: rows.find(x => x.id === r.managerId)?.email || "—" })), r => `<button data-id="${esc(r.id)}">Manage</button>`);
        content.querySelectorAll("[data-id]").forEach(b => b.onclick = () => {
            const r = rows.find(x => x.id === b.dataset.id), body = $("#dialogBody");
            body.innerHTML = `<h2>${esc(r.email)}</h2><form><div class="fields"><label>Role<select name="role">${["Admin", "Manager", "SalesExecutive"].map(x => option(x, x, r.role)).join("")}</select></label><label>Manager<select name="manager"><option value="">Unassigned</option>${rows.filter(x => x.role === "Manager" && x.active && x.id !== r.id).map(x => option(x.id, x.email, r.managerId)).join("")}</select></label><label>Active<input name="active" type="checkbox" ${r.active ? "checked" : ""}></label></div><p class="error"></p><div class="actions"><button type="button" data-close>Cancel</button><button type="button" data-unlock>Unlock account</button><button class="primary">Save</button></div></form>`;
            dialog.showModal(); const form = body.querySelector("form"); body.querySelector("[data-close]").onclick = () => dialog.close();
            const syncManager = () => { form.elements.manager.disabled = form.elements.role.value !== "SalesExecutive"; if (form.elements.manager.disabled) form.elements.manager.value = "" };
            form.elements.role.onchange = syncManager; syncManager();
            body.querySelector("[data-unlock]").onclick = async () => { try { await api("users/" + r.id + "/unlock", "POST", {}); note("Account unlocked."); dialog.close() } catch (e) { body.querySelector(".error").textContent = e.message } };
            form.onsubmit = async e => { e.preventDefault(); try { await api("users/" + r.id, "PUT", { role: form.elements.role.value, managerId: form.elements.role.value === "SalesExecutive" ? (form.elements.manager.value || null) : null, active: form.elements.active.checked }); dialog.close(); await start() } catch (err) { body.querySelector(".error").textContent = err.message } };
        });
    }
    window.addEventListener("hashchange", render); start();
})();
