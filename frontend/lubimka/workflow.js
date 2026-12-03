const member = JSON.parse(sessionStorage.getItem('user') || 'null');
const el = selector => document.querySelector(selector);
const reviews = el('#requests');
const isAdmin = member?.role === 'SystemAdmin';
const isLead = member?.role === 'TeamLead';

async function jsonRequest(path, method = 'GET', body) {
    const options = { method };
    if (body !== undefined) {
        options.headers = { 'Content-Type': 'application/json' };
        options.body = JSON.stringify(body);
    }
    const response = await apiFetch(path, options);
    if (!response.ok) {
        const problem = await response.json().catch(() => ({}));
        throw new Error(Object.values(problem.errors || {}).flat().join('\n')
            || problem.detail || problem.title || ('Ошибка ' + response.status));
    }
    return response.status === 204 ? null : response.json();
}

function action(button, handler) {
    button.addEventListener('click', async () => {
        button.disabled = true;
        try { await handler(); }
        catch (error) { alert(error.message); }
        finally { button.disabled = false; }
    });
}

async function requestsScreen(push = true) {
    showScreen('.requestsScreen', push);
    const list = el('#requestList');
    list.textContent = 'Загрузка…';
    const requests = await jsonRequest('/api/registration-requests');
    list.replaceChildren();
    if (!requests.length) list.textContent = 'Заявок на рассмотрение нет.';
    for (const candidate of requests) {
        const row = document.createElement('p');
        row.append(candidate.name + ' · ' + candidate.email + ' · ' + labels[candidate.role] + ' ');
        for (const [command, label] of [['approve','Утвердить'], ['reject','Отклонить']]) {
            const button = document.createElement('button');
            button.textContent = label;
            action(button, async () => {
                try { await jsonRequest('/api/registration-requests/' + candidate.id + '/' + command, 'POST'); }
                finally { await requestsScreen(false); }
            });
            row.append(button);
        }
        list.append(row);
    }
}

function handleForm(id, handler) {
    const form = el(id);
    form.addEventListener('submit', async event => {
        event.preventDefault();
        const button = event.submitter || form.querySelector('button');
        button.disabled = true;
        try { await handler(form, button); }
        catch (error) { alert(error.message); }
        finally { button.disabled = false; }
    });
}

async function updateActions(ticket) {
    currentSoftware = ticket.software;
    const plan = el('#plan');
    const review = el('#verify');
    plan.hidden = !(isLead && ticket.status === 'Unassigned');
    review.hidden = !(member?.role === 'Tester' && ticket.status === 'Review');
    el('#releaseResult').textContent = ticket.fixedInRelease ? 'Версия релиза: ' + ticket.fixedInRelease : '';
    if (!plan.hidden) {
        plan.reset();
        plan.elements.priority.value = ticket.priority;
        const users = await jsonRequest('/api/users');
        if (currentTicketId !== ticket.id) return;
        const select = plan.elements.assignee;
        select.replaceChildren(new Option('Выберите исполнителя', ''));
        for (const user of users.filter(u => ['Developer','TeamLead'].includes(u.role))) {
            select.add(new Option(user.name, String(user.id)));
        }
    }
    review.reset();
}

const labels = {
    Tester:'Тестировщик', Developer:'Разработчик', TeamLead:'Тимлид', SystemAdmin:'Системный администратор',
    Unassigned:'Не назначен', Assigned:'Назначен', InProgress:'В работе', Review:'Проверка',
    AwaitingMerge:'Ожидает слияния', Closed:'Закрыт', Low:'Низкий', Medium:'Средний', High:'Высокий', Critical:'Критический'
};
if (member) el('.post').textContent = labels[member.role] || member.role;
reviews.hidden = !(isAdmin || isLead);
el('.software').hidden = isAdmin;
el('.notifications').hidden = isAdmin;
el('#newSoftware').hidden = !isLead;
el('#mineFilter').parentElement.hidden = !['TeamLead','Developer'].includes(member?.role);
action(reviews, () => requestsScreen());
action(el('#logout'), () => { sessionStorage.removeItem('user'); location.replace('/loginregister.html'); });
action(el('#newSoftware'), () => { el('#softwareForm').hidden = !el('#softwareForm').hidden; });
handleForm('#softwareForm', async form => {
    await jsonRequest('/api/software', 'POST', Object.fromEntries(new FormData(form)));
    form.reset();
    form.hidden = true;
    await loadSoftware();
});
handleForm('#plan', async form => {
    const fields = form.elements;
    await jsonRequest('/api/tickets/' + currentTicketId + '/assign', 'POST', {
        assigneeId: Number(fields.assignee.value), deadline: new Date(fields.deadline.value).toISOString(),
        justification: fields.justification.value, priority: fields.priority.value
    });
    await openSoftware(currentSoftware);
});
handleForm('#verify', async (form, button) => {
    const choice = button.value;
    let body;
    if (choice === 'close') {
        const version = form.elements.version.value.trim();
        if (!version) throw new Error('Укажите версию релиза.');
        body = { releaseVersion: version };
    } else if (choice === 'return') {
        const reason = form.elements.reason.value.trim();
        if (!reason) throw new Error('Укажите причину возврата.');
        body = { reason };
    }
    await jsonRequest('/api/tickets/' + currentTicketId + '/' + choice, 'POST', body);
    await openSoftware(currentSoftware);
});
for (const selector of ['#statusFilter','#mineFilter']) {
    el(selector).addEventListener('change', () => openSoftware(currentSoftware, false).catch(e => alert(e.message)));
}
if (isAdmin) {
    history.replaceState({screen:'.requestsScreen'}, '', location.pathname);
    requestsScreen(false).catch(e => alert(e.message));
}
