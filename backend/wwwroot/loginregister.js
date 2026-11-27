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
    alert('Регистрация прошла. Подтвердите почту по письму, затем войдите.');
    changeScreen();
} else {
    alert('Не удалось зарегистрироваться');
}
});

document.querySelector('.login').addEventListener('click', async (event) => {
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
        window.location.href = '/index.html';
    } else if (authResponse.status === 403) {
        alert('Вход запрещён. Проверьте подтверждение почты.');
    } else {
        alert('Не удалось войти');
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
