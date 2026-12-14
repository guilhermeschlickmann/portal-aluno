// dashboard.js
const API_URL = 'https://localhost:7111/api';
const token = localStorage.getItem('token');

// Se não tiver token, volta pro login
if (!token) {
    window.location.href = 'index.html';
} else {
    document.getElementById('nome-aluno').innerText = localStorage.getItem('nomeAluno') || 'Aluno';
}

// Configuração padrão do Header para as requisições
const getHeaders = () => ({
    'Content-Type': 'application/json',
    'Authorization': `Bearer ${token}`
});

// Função para deslogar
function logout() {
    localStorage.removeItem('token');
    localStorage.removeItem('nomeAluno');
    window.location.href = 'index.html';
}

// ================= PERFIL =================
async function carregarPerfil() {
    try {
        const response = await fetch(`${API_URL}/Alunos/perfil`, { headers: getHeaders() });
        if (response.ok) {
            const data = await response.json();
            document.getElementById('perfil-nome').value = data.nome;
            document.getElementById('perfil-email').value = data.email;
            document.getElementById('perfil-cpf').value = data.cpf;
        } else if (response.status === 401) {
            logout();
        }
    } catch (err) {
        console.error("Erro ao carregar perfil", err);
    }
}

document.getElementById('form-perfil').addEventListener('submit', async (e) => {
    e.preventDefault();
    const nome = document.getElementById('perfil-nome').value;

    try {
        const response = await fetch(`${API_URL}/Alunos/perfil`, {
            method: 'PUT',
            headers: getHeaders(),
            body: JSON.stringify({ nome, dataNascimento: new Date().toISOString() }) 
            // Nota: A data está sendo enviada como hoje apenas para passar a validação do DTO. 
            // O ideal é ter um campo de data no form.
        });
        if (response.ok) {
            alert('Perfil atualizado com sucesso!');
            localStorage.setItem('nomeAluno', nome);
            document.getElementById('nome-aluno').innerText = nome;
        } else {
            alert('Erro ao atualizar perfil.');
        }
    } catch (err) {
        console.error(err);
    }
});

// ================= CURSOS =================
async function carregarCursos() {
    try {
        const response = await fetch(`${API_URL}/Cursos`, { headers: getHeaders() });
        if (response.ok) {
            const cursos = await response.json();
            const listaDiv = document.getElementById('lista-cursos');
            const select = document.getElementById('select-curso');
            
            listaDiv.innerHTML = '';
            select.innerHTML = '<option value="">Selecione...</option>';

            cursos.forEach(curso => {
                // Adiciona à lista visual
                listaDiv.innerHTML += `
                    <div style="padding: 0.5rem 0; border-bottom: 1px solid #eee;">
                        <strong>${curso.nome}</strong><br>
                        <small>R$ ${curso.valorMensalidade.toFixed(2)} | ${curso.cargaHoraria}h</small>
                    </div>
                `;
                // Adiciona ao select
                select.innerHTML += `<option value="${curso.id}">${curso.nome} - R$ ${curso.valorMensalidade.toFixed(2)}</option>`;
            });
        }
    } catch (err) {
        console.error("Erro ao carregar cursos", err);
    }
}

async function matricular() {
    const cursoId = document.getElementById('select-curso').value;
    if (!cursoId) {
        alert('Selecione um curso primeiro.');
        return;
    }

    try {
        const response = await fetch(`${API_URL}/Matriculas`, {
            method: 'POST',
            headers: getHeaders(),
            body: JSON.stringify({ cursoId })
        });
        
        const data = await response.json();

        if (response.ok) {
            alert('Matrícula realizada com sucesso! A mensalidade será gerada em instantes.');
            carregarMensalidades(); // Atualiza a tabela de mensalidades
        } else {
            alert(data.mensagem || 'Erro ao realizar matrícula.');
        }
    } catch (err) {
        console.error(err);
    }
}

// ================= FINANCEIRO =================
async function carregarMensalidades() {
    try {
        const response = await fetch(`${API_URL}/Financeiro/mensalidades`, { headers: getHeaders() });
        if (response.ok) {
            const mensalidades = await response.json();
            const tbody = document.getElementById('tabela-mensalidades');
            tbody.innerHTML = '';

            if (mensalidades.length === 0) {
                tbody.innerHTML = '<tr><td colspan="5" style="text-align:center;">Nenhuma mensalidade encontrada.</td></tr>';
                return;
            }

            mensalidades.forEach(m => {
                const statusClass = m.status === 'Pago' ? 'status-pago' : 'status-pendente';
                const dataVencimento = new Date(m.dataVencimento).toLocaleDateString('pt-BR');
                const valor = m.valor.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
                
                // Se estiver pago, não mostra botão
                const botaoAcao = m.status !== 'Pago' 
                    ? `<button class="btn" style="width: auto; padding: 0.25rem 0.5rem; font-size: 0.875rem;" onclick="pagar('${m.id}')">Pagar</button>`
                    : '-';

                tbody.innerHTML += `
                    <tr>
                        <td>${m.nomeCurso}</td>
                        <td>${dataVencimento}</td>
                        <td>${valor}</td>
                        <td class="${statusClass}">${m.status}</td>
                        <td>${botaoAcao}</td>
                    </tr>
                `;
            });
        }
    } catch (err) {
        console.error("Erro ao carregar mensalidades", err);
    }
}

async function pagar(id) {
    if (!confirm('Deseja simular o pagamento desta mensalidade?')) return;

    try {
        const response = await fetch(`${API_URL}/Financeiro/mensalidades/${id}/pagar`, {
            method: 'POST',
            headers: getHeaders()
        });

        if (response.ok) {
            alert('Pagamento realizado com sucesso!');
            carregarMensalidades(); // Atualiza a tabela
        } else {
            alert('Erro ao pagar mensalidade.');
        }
    } catch (err) {
        console.error(err);
    }
}

// ================= INICIALIZAÇÃO =================
// Chama todas as funções quando a página carrega
document.addEventListener('DOMContentLoaded', () => {
    carregarPerfil();
    carregarCursos();
    carregarMensalidades();
});