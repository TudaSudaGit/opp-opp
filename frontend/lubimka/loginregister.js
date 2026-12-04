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


let resendBusy = false;

function updateResendTimer() {
    const button = document.querySelector('.resendConfirmation');
    const until = Number(sessionStorage.getItem('resendUntil')) || 0;
    const seconds = Math.max(0, Math.ceil((until - Date.now()) / 1000));

    button.disabled = resendBusy || seconds > 0;
    button.textContent = seconds > 0
        ? 'Отправить повторно (' + seconds + ' с)'
        : 'Отправить письмо повторно';
}

async function sendAccountEmail(action, button) {
    const emailInput = document.getElementById('userEmail');
    const message = document.querySelector('.authMessage');

    if (!emailInput.reportValidity()) {
        return;
    }

    if (action === 'resend-confirmation') {
        const until = Number(sessionStorage.getItem('resendUntil')) || 0;

        if (resendBusy || until > Date.now()) {
            return;
        }

        resendBusy = true;
    }

    button.disabled = true;
    message.textContent = 'Отправка…';

    try {
        const response = await fetch('/api/auth/' + action, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ email: emailInput.value.trim() })
        });

        if (!response.ok) {
            const problem = await response.json().catch(() => ({}));
            message.textContent = problem.detail || problem.title || 'Не удалось отправить письмо. Код: ' + response.status;
            return;
        }

        if (action === 'resend-confirmation') {
            sessionStorage.setItem('resendUntil', String(Date.now() + 60000));
            message.textContent = 'Если аккаунт существует и почта ещё не подтверждена, на неё будет отправлено письмо.';
        } else {
            message.textContent = 'Если аккаунт существует, на указанную почту будет отправлена ссылка для смены пароля.';
        }
    } catch (error) {
        console.error(error);
        message.textContent = 'Нет соединения с сервером. Попробуйте ещё раз.';
    } finally {
        button.disabled = false;
        resendBusy = false;
        updateResendTimer();
    }
}

document.querySelector('.resendConfirmation').addEventListener('click', (event) => {
    sendAccountEmail('resend-confirmation', event.currentTarget).catch(console.error);
});

document.querySelector('.forgotPassword').addEventListener('click', (event) => {
    sendAccountEmail('forgot-password', event.currentTarget).catch(console.error);
});

updateResendTimer();
setInterval(updateResendTimer, 1000);

const resetParams = new URLSearchParams(window.location.search);
const resetToken = resetParams.get('token');

if (resetParams.get('action') === 'reset-password') {
    document.querySelector('.loginForm').classList.add('hidden');
    document.querySelector('.registerForm').classList.add('hidden');
    document.querySelector('.confirmationForm').classList.add('hidden');
    document.querySelector('.resetPasswordForm').classList.remove('hidden');

    history.replaceState(null, '', '/loginregister.html?action=reset-password');

    if (!resetToken) {
        document.querySelector('.resetPasswordMessage').textContent = 'Откройте полную ссылку восстановления из письма.';
        document.querySelector('.resetPassword').disabled = true;
    }
}

document.querySelector('.resetPasswordForm').addEventListener('submit', async (event) => {
    event.preventDefault();

    if (!resetToken) {
        return;
    }

    const form = event.currentTarget;
    const button = form.querySelector('.resetPassword');
    const message = form.querySelector('.resetPasswordMessage');
    const password = document.getElementById('newPassword').value;
    const repeat = document.getElementById('repeatPassword').value;

    if (password !== repeat) {
        message.textContent = 'Пароли не совпадают.';
        return;
    }

    button.disabled = true;

    try {
        const response = await fetch('/api/auth/reset-password', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                token: resetToken,
                newPassword: password
            })
        });

        if (!response.ok) {
            const problem = await response.json().catch(() => ({}));
            message.textContent = problem.detail || problem.title || 'Не удалось сменить пароль. Код: ' + response.status;
            return;
        }

        form.reset();
        sessionStorage.removeItem('user');
        message.textContent = 'Пароль изменён. Теперь перейдите ко входу.';
        button.classList.add('hidden');
    } catch (error) {
        console.error(error);
        message.textContent = 'Нет соединения с сервером. Попробуйте ещё раз.';
    } finally {
        button.disabled = false;
    }
});