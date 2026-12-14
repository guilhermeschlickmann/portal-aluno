// frontend/app.js
const API_URL = 'https://localhost:7111/api';

// Função para alternar entre Login e Cadastro
function toggleForms() {
    document.getElementById('login-section').classList.toggle('hidden');
    document.getElementById('register-section').classList.toggle('hidden');
}

// Tratamento do Formulário de Login
document.getElementById('form-login').addEventListener('submit', async (e) => {
    e.preventDefault();
    
    const email = document.getElementById('login-email').value;
    const senha = document.getElementById('login-senha').value;

    try {
        const response = await fetch(`${API_URL}/Auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ email, senha })
        });

        if (response.ok) {
            const data = await response.json();
            // Salva o token e o nome no localStorage
            localStorage.setItem('token', data.token);
            localStorage.setItem('nomeAluno', data.nome);
            
            // Redireciona para o dashboard
            window.location.href = 'dashboard.html';
        } else {
            const error = await response.json();
            alert(error.mensagem || 'Erro ao fazer login.');
        }
    } catch (err) {
        console.error(err);
        alert('Erro de conexão com o servidor.');
    }
});

// Tratamento do Formulário de Cadastro
document.getElementById('form-register').addEventListener('submit', async (e) => {
    e.preventDefault();
    
    const nome = document.getElementById('reg-nome').value;
    const email = document.getElementById('reg-email').value;
    const cpf = document.getElementById('reg-cpf').value;
    const dataNascimento = document.getElementById('reg-data').value; // Vem como YYYY-MM-DD
    const senha = document.getElementById('reg-senha').value;

    try {
        const response = await fetch(`${API_URL}/Auth/registrar`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ 
                nome, 
                email, 
                cpf, 
                dataNascimento: new Date(dataNascimento).toISOString(), 
                senha 
            })
        });

        if (response.ok) {
            alert('Cadastro realizado com sucesso! Faça login.');
            toggleForms(); // Volta pro login
        } else {
            const error = await response.json();
            alert(error.mensagem || 'Erro ao cadastrar. Verifique os dados.');
        }
    } catch (err) {
        console.error(err);
        alert('Erro de conexão com o servidor.');
    }
});

// Se já tiver um token salvo, pula direto pro dashboard
if (localStorage.getItem('token') && window.location.pathname.includes('index.html')) {
    window.location.href = 'dashboard.html';
}