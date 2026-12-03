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
    document.querySelector('.post').textContent = user.role;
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

async function openSoftware(software, addHistory = true) {
    if (currentSoftware?.id !== software.id) {
        document.querySelector('#statusFilter').value = '';
        document.querySelector('#mineFilter').checked = false;
    }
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
    const params = new URLSearchParams({softwareId: String(software.id)});
    const status = document.querySelector('#statusFilter').value;
    if (status) params.set('status', status);
    if (document.querySelector('#mineFilter').checked) params.set('assigneeId', user.id);
    const response = await apiFetch('/api/tickets?' + params);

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
        card.querySelector('.ticketPriority').textContent = labels[ticket.priority] || ticket.priority;
        card.querySelector('.ticketStatus').textContent = labels[ticket.status] || ticket.status;
        card.querySelector('.ticketDeadline').textContent =
            ticket.deadline ? new Date(ticket.deadline).toLocaleDateString('ru-RU') : 'Не задан';
        card.querySelector('.ticketAssignee').textContent =
            ticket.assignee ? ticket.assignee.name : 'Не назначен';
        card.querySelector('.ticketId').addEventListener('click', () => {
            openTicket(ticket.id).catch(console.error);
        });
        list.append(card);
    }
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

    screen.querySelector('.detailStatus').textContent = labels[ticket.status] || ticket.status;
    screen.querySelector('.detailAssignee').textContent =
        ticket.assignee ? ticket.assignee.name : 'Не назначен';
    screen.querySelector('.detailSoftware').textContent = ticket.software.name;
    screen.querySelector('.detailId').textContent = ticket.id;
    screen.querySelector('.detailTitle').textContent = ticket.title;
    screen.querySelector('.detailPriority').textContent = labels[ticket.priority] || ticket.priority;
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

    const canEdit =
        user &&
        (user.role === 'Developer' || user.role === 'TeamLead') &&
        ticket.assignee &&
        ticket.assignee.id === user.id;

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
    screen.querySelector('#commitUrl').value =
    ticket.commitOrMergeRequestUrl || '';
    screen.querySelector('#developerComment').value = '';   
    await updateActions(ticket);
    showScreen('.ticketDetailScreen', addHistory);
}


history.replaceState({ screen: '.softwareScreen' }, '', window.location.pathname);
if (JSON.parse(sessionStorage.getItem('user'))?.role !== 'SystemAdmin') loadSoftware().catch(console.error);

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
            await openSoftware(currentSoftware);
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
        console.error('Не удалось создать тикет:', response.status);
        return;
    }

    const ticket = await response.json();
    for (const file of files) {
        const formData = new FormData();
        formData.append('file', file);  

        const uploadResponse = await apiFetch(
            '/api/tickets/' + ticket.id + '/attachments',
            {
                method: 'POST',
                body: formData
            }
        );

        if (!uploadResponse.ok) {
            alert('Тикет создан, но файл «' + file.name + '» не загрузился');
            await openTicket(ticket.id);
            return;
        }
    }
    await openSoftware(currentSoftware);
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
        if (state?.screen === '.requestsScreen' || isAdmin) {
            await requestsScreen(false);
        } else if (!state || state.screen === '.softwareScreen') {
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
        } }
        catch (error) {
            console.error(error);
        }
});

document.querySelector('.openCreateTicket').addEventListener('click', () => {
    document.querySelector('.createTicketForm').reset();
    showScreen('.createTicketScreen');
});

document.querySelector('.cancelCreateTicket').addEventListener('click', () => {
    openSoftware(currentSoftware).catch(console.error);
});