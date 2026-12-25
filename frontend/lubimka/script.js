const roleNames = {
    Tester: 'Тестировщик',
    Developer: 'Разработчик',
    TeamLead: 'Тимлид',
    SystemAdmin: 'Системный администратор'
};

const statusNames = {
    Unassigned: 'Не назначен',
    Assigned: 'Назначен',
    InProgress: 'В работе',
    Review: 'На проверке',
    AwaitingMerge: 'Ожидает слияния',
    Closed: 'Закрыт'
};

const priorityNames = {
    Low: 'Низкий',
    Medium: 'Средний',
    High: 'Высокий',
    Critical: 'Критический'
};

async function apiFetch(url, options = {}) {
    const savedUser = sessionStorage.getItem('user');
    const user = savedUser ? JSON.parse(savedUser) : null;

    if (!user || !user.token) {
        window.location.replace('/loginregister.html');
        throw new Error('Нужно войти в аккаунт');
    }

    const response = await fetch(url, {
        ...options,
        headers: {
            ...options.headers,
            Authorization: 'Bearer ' + user.token
        }
    });

    if (response.status === 401) {
        sessionStorage.removeItem('user');
        window.location.replace('/loginregister.html');
        throw new Error('Сессия истекла. Войдите снова');
    }

    return response;
}

const savedUser = sessionStorage.getItem('user');
if (savedUser) {
    const user = JSON.parse(savedUser);
    document.querySelector('.name').textContent = user.name;
    document.querySelector('.post').textContent = roleNames[user.role] || user.role;
    if (user.role === 'SystemAdmin' || user.role === 'TeamLead') {
        document.querySelector('.openRequests').classList.remove('hidden');
    }
    if (user.role === 'TeamLead') {
        document.querySelector('.openCreateSoftware').classList.remove('hidden');
    }
    if (user.role === 'Developer' || user.role === 'TeamLead') {
        document.querySelector('.mineFilter').classList.remove('hidden');
        document.getElementById('assignedToMe').checked = user.role === 'Developer';
    }
}

const items = document.getElementsByClassName('name');
const avatarElement = document.getElementsByClassName('avatar');
const nameParts = items[0].textContent.trim().split(/\s+/);
let initials = '';
initials += nameParts[0][0];
if (nameParts[1]) {
    initials += nameParts[1][0];
}
avatarElement[0].textContent = initials;
let currentTicketId = null;

let currentSoftware = null;

function showScreen(selector, addHistory = true) {
    document.querySelectorAll('.screen').forEach(screen => {
        screen.classList.add('hidden');
    });
    document.querySelector(selector).classList.remove('hidden');

    if (addHistory) {
        history.pushState({
            screen: selector,
            software: currentSoftware,
            ticketId: currentTicketId
        }, '', window.location.pathname);
    }
}


async function loadSoftware() {
    const response = await apiFetch('/api/software');

    if (!response.ok) {
        console.error('Ошибка загрузки ПО:', response.status);
        return;
    }

    const softwareList = await response.json();
    const list = document.querySelector('.list');
    const template = document.getElementById('softwareTemplate');
    list.replaceChildren();

    for (const software of softwareList) {
        const card = template.content.cloneNode(true);
        card.querySelector('.softwareName').textContent = software.name;
        card.querySelector('.softwareDescription').textContent = software.description;
        card.querySelector('.softwareVersion').textContent = software.currentVersion;
        card.querySelector('.selectSoft').dataset.softwareId = software.id;
        const openButton = card.querySelector('.selectSoft');
        openButton.addEventListener('click', () => {
            openSoftware(software).catch(console.error);
        });
        list.append(card);
    }
}

async function loadNotifications() {
    const savedUser = sessionStorage.getItem('user');

    if (!savedUser) {
        console.error('Пользователь не вошёл');
        return;
    }

    const user = JSON.parse(savedUser);
    const response = await apiFetch('/api/users/' + user.id + '/notifications');

    if (!response.ok) {
        console.error('Ошибка загрузки уведомлений:', response.status);
        return;
    }

    const notificationList = await response.json();
    const list = document.querySelector('.notificationList');
    const template = document.getElementById('notificationTemplate');
    list.replaceChildren();

    for (const notification of notificationList) {
        const card = template.content.cloneNode(true);
        card.querySelector('.notId').textContent = notification.id;
        card.querySelector('.notInformation').textContent = notification.text;
        card.querySelector('.notId').addEventListener('click', () => {
            openTicket(notification.ticketId).catch(console.error);
        });
        list.append(card);
    }
}

async function decideRequest(id, decision) {
    const buttons = document.querySelectorAll('.requestActions button');

    buttons.forEach(button => {
        button.disabled = true;
    });

    try {
        const response = await apiFetch('/api/registration-requests/' + id + '/' + decision, { method: 'POST' });

        if (!response.ok) {
            alert('Не удалось обработать заявку. Код: ' + response.status);
            return;
        }

        await loadRequests();
    } catch (error) {
        console.error(error);
        alert('Не удалось обработать заявку. Попробуйте ещё раз.');
    } finally {
        buttons.forEach(button => {
            button.disabled = false;
        });
    }
}

async function loadRequests() {
    const list = document.querySelector('.requestList');
    const template = document.getElementById('requestTemplate');
    const message = document.querySelector('.requestMessage');

    list.replaceChildren();
    message.textContent = 'Загрузка заявок…';

    try {
        const response = await apiFetch('/api/registration-requests');

        if (!response.ok) {
            message.textContent = 'Не удалось загрузить заявки. Код: ' + response.status;
            return;
        }

        const requests = await response.json();

        message.textContent = requests.length === 0 ? 'Нет заявок на рассмотрение.' : '';

        for (const request of requests) {
            const card = template.content.cloneNode(true);

            card.querySelector('.requestName').textContent = request.name;
            card.querySelector('.requestEmail').textContent = request.email;
            card.querySelector('.requestRole').textContent = request.role;
            const approveButton = card.querySelector('.approveRequest');
            const rejectButton = card.querySelector('.rejectRequest');

            approveButton.addEventListener('click', () => {
                decideRequest(request.id, 'approve').catch(console.error);
            });

            rejectButton.addEventListener('click', () => {
                decideRequest(request.id, 'reject').catch(console.error);
            });
            list.append(card);
        }
    } catch (error) {
        console.error(error);
        message.textContent = 'Не удалось загрузить заявки. Попробуйте ещё раз.';
    }
}

async function openSoftware(software, addHistory = true) {
    currentSoftware = software;
    showScreen('.ticketScreen', addHistory);
    document.querySelector('.ticketScreen .pageTitle').textContent = software.name;
    const savedUser = sessionStorage.getItem('user');
    const user = savedUser ? JSON.parse(savedUser) : null;

    const button = document.querySelector('.openCreateTicket');
    button.classList.add('hidden');

    if (user && user.role === 'Tester') {
        button.classList.remove('hidden');
    }
    const status = document.getElementById('ticketStatusFilter').value;

    let url = '/api/tickets?softwareId=' + software.id;

    if (status !== '') {
        url += '&status=' + status;
    }

    if (user && (user.role === 'Developer' || user.role === 'TeamLead') && document.getElementById('assignedToMe').checked) {
        url += '&assigneeId=' + user.id;
    }

    const response = await apiFetch(url);

    if (!response.ok) {
        console.error('Ошибка загрузки тикетов:', response.status);
        return;
    }

    const ticketList = await response.json();
    const list = document.querySelector('.ticketList');
    const template = document.getElementById('ticketTemplate');
    list.replaceChildren();

    for (const ticket of ticketList) {
        const card = template.content.cloneNode(true);
        card.querySelector('.ticketId').textContent = ticket.id;
        card.querySelector('.ticketTitle').textContent = ticket.title;
        card.querySelector('.ticketPriority').textContent = priorityNames[ticket.priority] || ticket.priority;
        card.querySelector('.ticketStatus').textContent = statusNames[ticket.status] || ticket.status;
        card.querySelector('.ticketDeadline').textContent = ticket.deadline ? new Date(ticket.deadline).toLocaleDateString('ru-RU') : 'Не задан';
        card.querySelector('.ticketAssignee').textContent = ticket.assignee ? ticket.assignee.name : 'Не назначен';
        card.querySelector('.ticketId').addEventListener('click', () => {
            openTicket(ticket.id).catch(console.error);
        });
        list.append(card);
    }
}

async function loadAssignees() {
    const response = await apiFetch('/api/users');

    if (!response.ok) {
        alert('Не удалось загрузить исполнителей. Код: ' + response.status);
        return false;
    }

    const users = await response.json();
    const select = document.getElementById('planAssignee');

    select.replaceChildren();

    const placeholder = document.createElement('option');
    placeholder.value = '';
    placeholder.textContent = 'Выберите исполнителя';
    select.append(placeholder);

    for (const user of users) {
        if (user.role === 'Developer' || user.role === 'TeamLead') {
            const option = document.createElement('option');
            option.value = user.id;
            option.textContent = user.name;
            select.append(option);
        }
    }

    return true;
}

async function openTicket(ticketId, addHistory = true) {
    const response = await apiFetch('/api/tickets/' + ticketId);

    if (!response.ok) {
        console.error('Ошибка загрузки тикета:', response.status);
        return;
    }

    const ticket = await response.json();
    currentTicketId = ticket.id;
    const screen = document.querySelector('.ticketDetailScreen');

    screen.querySelector('.detailStatus').textContent = statusNames[ticket.status] || ticket.status;
    screen.querySelector('.detailAssignee').textContent = ticket.assignee ? ticket.assignee.name : 'Не назначен';
    screen.querySelector('.detailSoftware').textContent = ticket.software.name;
    screen.querySelector('.detailId').textContent = ticket.id;
    screen.querySelector('.detailTitle').textContent = ticket.title;
    screen.querySelector('.detailPriority').textContent = priorityNames[ticket.priority] || ticket.priority;
    screen.querySelector('.detailDescription').textContent = ticket.description;
    screen.querySelector('.detailSteps').textContent = ticket.stepsToReproduce;
    const list = screen.querySelector('.commentList');
    const template = document.getElementById('commentTemplate');
    list.replaceChildren();

    for (const comment of ticket.comments) {
        const card = template.content.cloneNode(true);
        const element = card.querySelector('.ticketComment');

        element.textContent = comment.text;
        element.title = comment.author.name;

        if (comment.author.role === 'TeamLead') {
            element.classList.add('teamLeadComment');
            element.title = 'Тимлид: ' + comment.author.name;
        }

        if (comment.author.role === 'Tester') {
            element.classList.add('testerComment');
            element.title = 'Тестировщик: ' + comment.author.name;
        }

        list.append(card);
    }
    const attachments = screen.querySelector('.detailAttachments');
    attachments.replaceChildren();

    for (const attachment of ticket.attachments) {
        const row = document.createElement('div');
        const link = document.createElement('a');

        link.textContent = attachment.fileName;
        link.href = '/api/attachments/' + attachment.id;
        link.addEventListener('click', async (event) => {
            event.preventDefault();

            try {
                const response = await apiFetch('/api/attachments/' + attachment.id);

                if (!response.ok) {
                    console.error('Ошибка скачивания файла:', response.status);
                    return;
                }

                const blob = await response.blob();
                const url = URL.createObjectURL(blob);
                const download = document.createElement('a');
                download.href = url;
                download.download = attachment.fileName;
                document.body.append(download);
                download.click();
                download.remove();
                setTimeout(() => URL.revokeObjectURL(url), 60000);
            } catch (error) {
                console.error(error);
            }
        });

        row.append(link);
        attachments.append(row);
    }
    

    if (!ticket.attachments.length) {
        attachments.textContent = 'Нет прикреплённых файлов';
    }
    const savedUser = sessionStorage.getItem('user');
    const user = savedUser ? JSON.parse(savedUser) : null;

    const testerForm = screen.querySelector('.testerReviewForm');

    testerForm.classList.add('hidden');
    testerForm.reset();

    if (user && user.role === 'Tester' && ticket.status === 'Review') {
        testerForm.classList.remove('hidden');
    }

    const release = screen.querySelector('.detailRelease');

    release.classList.add('hidden');
    release.textContent = '';

    if (ticket.fixedInRelease) {
        release.textContent = 'Исправлено в версии: ' + ticket.fixedInRelease;
        release.classList.remove('hidden');
    }
    const planForm = screen.querySelector('.planTicketForm');

    planForm.classList.add('hidden');
    planForm.reset();

    document.getElementById('planPriority').value = ticket.priority;
    const priorityForm = screen.querySelector('.priorityForm');

    priorityForm.classList.add('hidden');
    
    if (user && user.role === 'TeamLead' && ticket.status !== 'Closed') {
        priorityForm.classList.remove('hidden');
    }
    if (user && user.role === 'TeamLead' && ticket.status === 'Unassigned') {
        const loaded = await loadAssignees();

        if (loaded && currentTicketId === ticket.id) {
            planForm.classList.remove('hidden');
        }
    }
    const canEdit = user && (user.role === 'Developer' || user.role === 'TeamLead') && ticket.assignee && ticket.assignee.id === user.id;

    screen.querySelector('.takeTicket').classList.add('hidden');
    screen.querySelector('.sendToReview').classList.add('hidden');
    screen.querySelector('.reviewFields').classList.add('hidden');

    if (canEdit) {
        if (ticket.status === 'Assigned' || ticket.status === 'AwaitingMerge') {
            screen.querySelector('.takeTicket').classList.remove('hidden');
        }

        if (ticket.status === 'InProgress') {
            screen.querySelector('.sendToReview').classList.remove('hidden');
            screen.querySelector('.reviewFields').classList.remove('hidden');
        }
    }
    const commitBlock = screen.querySelector('.detailCommitBlock');
    const commitLink = screen.querySelector('.detailCommitLink');

    commitBlock.classList.add('hidden');
    commitLink.removeAttribute('href');

    if (ticket.commitOrMergeRequestUrl) {
        const url = new URL(ticket.commitOrMergeRequestUrl);

        if (url.protocol === 'http:' || url.protocol === 'https:') {
            commitLink.href = url.href;

            if (ticket.status !== 'InProgress') {
                commitBlock.classList.remove('hidden');
            }
        }
    }
    screen.querySelector('#commitUrl').value = ticket.commitOrMergeRequestUrl || '';
    screen.querySelector('#developerComment').value = '';
    showScreen('.ticketDetailScreen', addHistory);
}



const currentUser = savedUser ? JSON.parse(savedUser) : null;
const isAdmin = currentUser && currentUser.role === 'SystemAdmin';
const startScreen = isAdmin ? '.requestScreen' : '.softwareScreen';

history.replaceState({ screen: startScreen }, '', window.location.pathname);
showScreen(startScreen, false);

if (isAdmin) {
    document.querySelector('.software').classList.add('hidden');
    document.querySelector('.notifications').classList.add('hidden');
    loadRequests().catch(console.error);
} else {
    loadSoftware().catch(console.error);
}

document.querySelector('.software').addEventListener('click', () => {
    showScreen('.softwareScreen');
    loadSoftware().catch(console.error);
});

document.querySelector('.notifications').addEventListener('click', () => {
    showScreen('.notificationScreen');
    loadNotifications().catch(console.error);
});

document.querySelector('.sendToReview').addEventListener('click', async (event) => {
    const user = JSON.parse(sessionStorage.getItem('user'));

    if (!user || currentTicketId === null) {
        return;
    }

    const commitUrl = document.getElementById('commitUrl');
    const comment = document.getElementById('developerComment');

    if (!commitUrl.reportValidity()) {
        return;
    }

    const button = event.currentTarget;
    const ticketId = currentTicketId;
    button.disabled = true;

    try {
        const response = await apiFetch('/api/tickets/' + ticketId + '/review', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                commitOrMergeRequestUrl: commitUrl.value.trim(),
                comment: comment.value
            })
        });

        if (!response.ok) {
            console.error('Не удалось отправить на проверку:', response.status);
            return;
        }

        if (currentTicketId === ticketId) {
            await openTicket(ticketId, false);
        }
    } catch (error) {
        console.error(error);
    } finally {
        button.disabled = false;
    }
});

document.querySelector('.takeTicket').addEventListener('click', async (event) => {
    if (currentTicketId === null) {
        return;
    }

    const button = event.currentTarget;
    const ticketId = currentTicketId;
    button.disabled = true;

    try {
        const response = await apiFetch('/api/tickets/' + ticketId + '/take', {
            method: 'POST'
        });

        if (!response.ok) {
            console.error('Не удалось взять тикет в работу:', response.status);
            return;
        }

        if (currentTicketId === ticketId) {
            await openTicket(ticketId, false);
        }
    } catch (error) {
        console.error(error);
    } finally {
        button.disabled = false;
    }
});

['ticketTitle', 'ticketDescription', 'ticketSteps'].forEach(id => {
    const field = document.getElementById(id);

    field.addEventListener('input', () => {
        field.setCustomValidity(
            field.value.trim() ? '' : 'Заполните поле: одни пробелы недопустимы.'
        );
    });
});
document.querySelector('.createTicketForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    if (!currentSoftware) {
        return;
    }

    const files = document.getElementById('ticketFiles').files;

    if (files.length > 10) {
        alert('Можно прикрепить не больше 10 файлов');
        return;
    }

    for (const file of files) {
        if (file.size === 0) {
            alert('Файл «' + file.name + '» пустой');
            return;
        }

        if (file.size > 15 * 1024 * 1024) {
            alert('Файл «' + file.name + '» больше 15 МБ');
            return;
        }
    }
    const button = document.querySelector('.submitTicket');
    button.disabled = true;

    try {
        const data = {
            softwareId: currentSoftware.id,
            title: document.getElementById('ticketTitle').value,
            description: document.getElementById('ticketDescription').value,
            stepsToReproduce: document.getElementById('ticketSteps').value,
            priority: document.getElementById('ticketPriority').value
        };

        const response = await apiFetch('/api/tickets', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(data)
        });

        if (!response.ok) {
            const error = await response.json();

            alert(
                error.errors
                    ? Object.values(error.errors).flat().join('\n')
                    : error.detail || error.title || 'Ошибка создания тикета'
            );

            return;
        }

        const ticket = await response.json();
        for (const file of files) {
            const formData = new FormData();
            formData.append('file', file);

            const uploadResponse = await apiFetch('/api/tickets/' + ticket.id + '/attachments', {
                method: 'POST',
                body: formData
            });

            if (!uploadResponse.ok) {
                alert('Тикет создан, но файл «' + file.name + '» не загрузился');
                await openTicket(ticket.id);
                return;
            }
        }
        await openTicket(ticket.id);
    } catch (error) {
        console.error(error);
        alert('Ошибка соединения.');
    } finally {
        button.disabled = false;
    }
});

window.addEventListener('popstate', async (event) => {
    const state = event.state;

    try {
        if (!state || state.screen === '.softwareScreen') {
            showScreen('.softwareScreen', false);
            await loadSoftware();
        } else if (state.screen === '.ticketScreen' && state.software) {
            await openSoftware(state.software, false);
        } else if (state.screen === '.ticketDetailScreen' && state.ticketId) {
            await openTicket(state.ticketId, false);
        } else if (state.screen === '.notificationScreen') {
            showScreen('.notificationScreen', false);
            await loadNotifications();
        } else if (state.screen === '.createTicketScreen' && state.software) {
            currentSoftware = state.software;
            showScreen('.createTicketScreen', false);
        } else if (state.screen === '.requestScreen') {
            showScreen('.requestScreen', false);
            await loadRequests();
        }
    } catch (error) {
        console.error(error);
    }
});

document.querySelector('.openCreateTicket').addEventListener('click', () => {
    document.querySelector('.createTicketForm').reset();
    ['ticketTitle', 'ticketDescription', 'ticketSteps'].forEach(id => {
        document.getElementById(id).setCustomValidity('');
    });
    showScreen('.createTicketScreen');
});

document.querySelector('.cancelCreateTicket').addEventListener('click', () => {
    openSoftware(currentSoftware).catch(console.error);
});

document.getElementById('ticketStatusFilter').addEventListener('change', () => {
    if (!currentSoftware) {
        return;
    }

    openSoftware(currentSoftware, false).catch(console.error);
});

document.querySelector('.logout').addEventListener('click', () => {
    sessionStorage.removeItem('user');
    window.location.replace('/loginregister.html');
});

document.querySelector('.openRequests').addEventListener('click', () => {
    showScreen('.requestScreen');
    loadRequests().catch(console.error);
});

document.querySelector('.openCreateSoftware').addEventListener('click', () => {
    document.querySelector('.createSoftwareForm').classList.remove('hidden');

    document.querySelector('.openCreateSoftware').classList.add('hidden');
});

document.querySelector('.cancelCreateSoftware').addEventListener('click', () => {
    const form = document.querySelector('.createSoftwareForm');

    form.reset();
    form.classList.add('hidden');

    document.querySelector('.openCreateSoftware').classList.remove('hidden');
});

document.querySelector('.createSoftwareForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    const form = event.currentTarget;
    const saveButton = form.querySelector('.saveSoftware');
    const cancelButton = form.querySelector('.cancelCreateSoftware');

    const data = {
        name: document.getElementById('softwareName').value.trim(),
        description: document.getElementById('softwareDescription').value.trim(),
        currentVersion: document.getElementById('softwareVersion').value.trim(),
        repositoryUrl: document.getElementById('softwareRepository').value.trim()
    };

    saveButton.disabled = true;
    cancelButton.disabled = true;

    try {
        const response = await apiFetch('/api/software', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(data)
        });

        if (!response.ok) {
            const problem = await response.json().catch(() => ({}));

            alert(problem.detail || problem.title || 'Не удалось добавить ПО. Код: ' + response.status);
            return;
        }

        form.reset();
        form.classList.add('hidden');

        document.querySelector('.openCreateSoftware').classList.remove('hidden');

        await loadSoftware();
    } catch (error) {
        console.error(error);
        alert('Не удалось завершить операцию. Проверьте список ПО.');
    } finally {
        saveButton.disabled = false;
        cancelButton.disabled = false;
    }
});

document.querySelector('.planTicketForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    if (currentTicketId === null) {
        return;
    }

    const form = event.currentTarget;
    const button = form.querySelector('.saveTicketPlan');
    const ticketId = currentTicketId;
    const deadline = new Date(document.getElementById('planDeadline').value);
    const justification = document.getElementById('planJustification').value.trim();

    if (Number.isNaN(deadline.getTime()) || deadline <= new Date()) {
        alert('Дедлайн должен быть в будущем.');
        return;
    }

    if (justification === '') {
        alert('Укажите обоснование дедлайна.');
        return;
    }

    const data = {
        assigneeId: Number(document.getElementById('planAssignee').value),
        deadline: deadline.toISOString(),
        justification: justification,
        priority: document.getElementById('planPriority').value
    };

    button.disabled = true;

    try {
        const response = await apiFetch('/api/tickets/' + ticketId + '/assign', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(data)
        });

        if (!response.ok) {
            const problem = await response.json().catch(() => ({}));
            alert(problem.detail || problem.title || 'Не удалось назначить тикет. Код: ' + response.status);
            return;
        }

        if (currentTicketId === ticketId) {
            await openTicket(ticketId, false);
        }
    } catch (error) {
        console.error(error);
        alert('Не удалось завершить назначение. Обновите тикет и проверьте его состояние.');
    } finally {
        button.disabled = false;
    }
});

document.querySelector('.priorityForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    if (currentTicketId === null) {
        return;
    }

    const ticketId = currentTicketId;
    const button = event.currentTarget.querySelector('.saveTicketPriority');
    const data = {
        priority: document.getElementById('planPriority').value
    };

    button.disabled = true;

    try {
        const response = await apiFetch('/api/tickets/' + ticketId + '/priority', {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(data)
        });

        if (!response.ok) {
            alert('Не удалось изменить приоритет. Код: ' + response.status);
            return;
        }

        if (currentTicketId === ticketId) {
            await openTicket(ticketId, false);
        }
    } catch (error) {
        console.error(error);
    } finally {
        button.disabled = false;
    }
});

document.querySelector('.testerReviewForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    if (currentTicketId === null || !event.submitter) {
        return;
    }

    const form = event.currentTarget;
    const ticketId = currentTicketId;
    const action = event.submitter.value;
    const data = {};

    if (action === 'close') {
        data.releaseVersion = document.getElementById('releaseVersion').value.trim();

        if (data.releaseVersion === '') {
            alert('Укажите версию релиза.');
            return;
        }
    }

    if (action === 'return') {
        data.reason = document.getElementById('returnReason').value.trim();

        if (data.reason === '') {
            alert('Укажите причину возврата.');
            return;
        }
    }

    const buttons = form.querySelectorAll('button');

    buttons.forEach(button => {
        button.disabled = true;
    });

    try {
        const response = await apiFetch('/api/tickets/' + ticketId + '/' + action, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(data)
        });

        if (!response.ok) {
            const problem = await response.json().catch(() => ({}));
            alert(problem.detail || problem.title || 'Не удалось обработать тикет. Код: ' + response.status);
            return;
        }

        if (currentTicketId === ticketId) {
            await openTicket(ticketId, false);
        }
    } catch (error) {
        console.error(error);
        alert('Не удалось завершить операцию. Обновите тикет и проверьте его состояние.');
    } finally {
        buttons.forEach(button => {
            button.disabled = false;
        });
    }
});

document.getElementById('assignedToMe').addEventListener('change', () => {
    if (currentSoftware) {
        openSoftware(currentSoftware, false).catch(console.error);
    }
});
