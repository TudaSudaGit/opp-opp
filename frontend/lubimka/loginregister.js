const domains = ['mail.ru', 'bk.ru', 'inbox.ru', 'list.ru', 'internet.ru',
    'vk.com', 'yandex.ru', 'ya.ru', 'rambler.ru',
    'lenta.ru', 'myrambler.ru', 'autorambler.ru', 'ro.ru'];
const email = document.getElementById('regEmail');
email.addEventListener('input', () => {
    const value = email.value.toLowerCase();
    const valid = domains.some(domain => value.endsWith('@' + domain));
    email.setCustomValidity(valid ? '' : 'Разрешённые домены: ' + domains.join(', '));});

document.querySelector('.registerForm').addEventListener('submit', async (event) => {
    event.preventDefault(); 
    if (!domains.some(domain => email.value.toLowerCase().endsWith('@' + domain))) return;
    const regData = {
        name: document.getElementById('name').value + ' ' +
            document.getElementById('surname').value,
        role: document.getElementById('role').value,
        email: document.getElementById('regEmail').value,
        password: document.getElementById('regPassword').value
    };

    const regResponse = await fetch('/api/auth/register', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(regData)
});
    if (regResponse.status === 201) {
        alert('Заявка создана. Подтвердите почту и дождитесь утверждения.');
        changeScreen();
    } else {
        const problem = await regResponse.json().catch(() => ({}));

        alert(
            problem.detail ||
            problem.title ||
            'Не удалось зарегистрироваться. Код: ' + regResponse.status
        );
    }
});

document.querySelector('.loginForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    const authData = {
        email: document.getElementById('userEmail').value,
        password: document.getElementById('userPassword').value
    };

    const authResponse = await fetch('/api/auth/login', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(authData)
    });
    if (authResponse.status === 200) {
        const user = await authResponse.json();
        sessionStorage.setItem('user', JSON.stringify(user));
        window.location.replace('/index.html');
    } else {
        const problem = await authResponse.json().catch(() => ({}));

        alert(
            problem.detail ||
            problem.title ||
            'Не удалось войти. Код: ' + authResponse.status
        );
    }
});

function changeScreen() {
    const s1 = document.getElementsByClassName('loginForm');
    const s2 = document.getElementsByClassName('registerForm');
    s1[0].classList.toggle('hidden');
    s1[0].classList.toggle('active');
    s2[0].classList.toggle('hidden');
    s2[0].classList.toggle('active');
}


const confirmationToken = new URLSearchParams(window.location.search).get('token');

if (window.location.pathname === '/confirm-email') {
    document.querySelector('.loginForm').classList.add('hidden');
    document.querySelector('.registerForm').classList.add('hidden');
    document.querySelector('.confirmationForm').classList.remove('hidden');

    history.replaceState(null, '', '/confirm-email');

    if (!confirmationToken) {
        document.querySelector('.confirmationMessage').textContent =
            'В ссылке нет токена. Откройте полную ссылку из письма.';
        document.querySelector('.confirmEmail').disabled = true;
    }
}

document.querySelector('.confirmationForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    if (!confirmationToken) {
        return;
    }

    const button = document.querySelector('.confirmEmail');
    const message = document.querySelector('.confirmationMessage');
    button.disabled = true;

    try {
        const response = await fetch('/api/auth/confirm-email', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ token: confirmationToken })
        });

        if (response.status === 204) {
            message.textContent = 'Почта подтверждена. После утверждения заявки вы сможете войти.';
            button.classList.add('hidden');
        } else if (response.status === 400) {
            message.textContent = 'Ссылка устарела или уже использована.';
        } else {
            message.textContent = 'Не удалось подтвердить почту. Код: ' + response.status;
        }
    } catch (error) {
        console.error(error);
        message.textContent = 'Нет соединения с сервером. Попробуйте ещё раз.';
    } finally {
        button.disabled = false;
    }
});


