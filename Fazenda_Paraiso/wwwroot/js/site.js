const linhasPorPagina = 10;
let paginaAtual = 1;

function normalizar(str) {
    return (str || "")
        .toString()
        .toLowerCase()
        .normalize("NFD")
        .replace(/[\u0300-\u036f]/g, "")
        .trim();
}

function setFiltroAtivo(tipo) {
    document.querySelectorAll('.btn-filtro').forEach(b => b.classList.remove('btn-filtro-active'));
    const btn = Array.from(document.querySelectorAll('.btn-filtro'))
        .find(b => normalizar(b.getAttribute('data-experiencia')) === normalizar(tipo));
    if (btn) btn.classList.add('btn-filtro-active');
}

function atualizarCards(linhasFiltradas) {

    const totalReservas = document.getElementById('totalReservas');
    const reservasAtivas = document.getElementById('reservasAtivas');
    const reservasFinalizadas = document.getElementById('reservasFinalizadas');
    const totalAdultos = document.getElementById('totalAdultos');
    const totalCriancas = document.getElementById('totalCriancas');

    // Se não existir os cards, sai da função
    if (!totalReservas || !reservasAtivas || !reservasFinalizadas || !totalAdultos || !totalCriancas) {
        return;
    }

    const total = linhasFiltradas.length;
    totalReservas.textContent = total;

    reservasAtivas.textContent = linhasFiltradas.filter(row => {
        const status = normalizar(row.children[9]?.textContent);
        return status === 'ativo' || status === 'ativa' || status === 'confirmado';
    }).length;

    reservasFinalizadas.textContent = linhasFiltradas.filter(row => {
        const status = normalizar(row.children[9]?.textContent);
        return status === 'finalizado' || status === 'encerrado';
    }).length;

    totalAdultos.textContent = linhasFiltradas.reduce((acc, row) =>
        acc + (parseInt(row.children[4]?.textContent || 0, 10) || 0), 0);

    totalCriancas.textContent = linhasFiltradas.reduce((acc, row) =>
        acc + (parseInt(row.children[5]?.textContent || 0, 10) || 0), 0);
}

function filtrarEAtualizar() {
    const tipoFiltro = normalizar(document.querySelector('.btn-filtro-active')?.getAttribute('data-experiencia') || 'todos');
    const termoNome = normalizar(document.getElementById('pesquisaNome')?.value || '');
    const filtroData = document.getElementById('filtroData')?.value || '';

    const todasLinhas = Array.from(document.querySelectorAll('#reservasList tbody tr'));
    const linhasFiltradas = todasLinhas.filter(row => {
        const tipo = normalizar(row.getAttribute('data-experiencia'));
        const nome = normalizar(row.children[7]?.textContent || ''); // Nome td 8
        const dataTexto = (row.children[1]?.textContent || '').trim(); // Data td 2
        const partes = dataTexto.split('/');
        const dataFormatada = partes.length === 3 ? `${partes[2]}-${partes[1].padStart(2, '0')}-${partes[0].padStart(2, '0')}` : '';

        const mostrarTipo = tipoFiltro === 'todos' || tipo === tipoFiltro;
        const mostrarNome = nome.includes(termoNome);
        const mostrarData = filtroData === '' || dataFormatada === filtroData;

        return mostrarTipo && mostrarNome && mostrarData;
    });

    // Paginação
    const inicio = (paginaAtual - 1) * linhasPorPagina;
    const fim = inicio + linhasPorPagina;

    todasLinhas.forEach(l => l.style.display = 'none');
    linhasFiltradas.slice(inicio, fim).forEach(l => l.style.display = '');

    // Atualiza cards
    atualizarCards(linhasFiltradas);

    // Renderiza paginação
    const totalPaginas = Math.ceil(linhasFiltradas.length / linhasPorPagina);
    const paginacaoDiv = document.getElementById('paginacao');
    if (!paginacaoDiv) return;
    paginacaoDiv.innerHTML = '';

    if (totalPaginas > 1) {
        const btnAnterior = document.createElement('button');
        btnAnterior.textContent = 'Anterior';
        btnAnterior.disabled = paginaAtual === 1;
        btnAnterior.addEventListener('click', () => { paginaAtual--; filtrarEAtualizar(); });
        paginacaoDiv.appendChild(btnAnterior);

        for (let i = 1; i <= totalPaginas; i++) {
            const btn = document.createElement('button');
            btn.textContent = i;
            if (i === paginaAtual) btn.disabled = true;
            btn.addEventListener('click', () => { paginaAtual = i; filtrarEAtualizar(); });
            paginacaoDiv.appendChild(btn);
        }

        const btnProximo = document.createElement('button');
        btnProximo.textContent = 'Próximo';
        btnProximo.disabled = paginaAtual === totalPaginas;
        btnProximo.addEventListener('click', () => { paginaAtual++; filtrarEAtualizar(); });
        paginacaoDiv.appendChild(btnProximo);
    }
}

// Encerrar reserva
async function encerrarReserva(id) {
    if (!confirm('Deseja realmente encerrar esta reserva?')) return;
    try {
        const formData = new URLSearchParams();
        formData.append("id", id);
        const response = await fetch('/Reserva/Encerrar', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: formData
        });
        const result = await response.json();
        if (result.sucesso) {
            alert(result.message || 'Reserva encerrada com sucesso!');
            location.reload();
        } else {
            alert('Erro: ' + (result.erro || result.message));
        }
    } catch (err) {
        alert('Erro na requisição: ' + err.message);
    }
}

// Modal de edição
function iniciarModalEdicao() {
    document.querySelectorAll(".btn-editar").forEach(btn => {
        btn.addEventListener("click", function () {
            const row = this.closest("tr");

            document.getElementById("editId").value = row.getAttribute("data-id");
            document.getElementById("editData").value = row.children[1].textContent.trim();
            document.getElementById("editHorario").value = row.children[2].textContent.trim();
            document.getElementById("editTipo").value = row.children[3].textContent.trim();
            document.getElementById("editQuantidadeAdultos").value = row.children[4].textContent.trim();
            document.getElementById("editQuantidadeCriancas").value = row.children[5].textContent.trim();
            document.getElementById("editQuantidadeBebes").value = row.children[6].textContent.trim();
            document.getElementById("editNome").value = row.children[7].textContent.trim();
            document.getElementById("editTelefone").value = row.children[8].textContent.trim();
            document.getElementById("editStatus").value = row.children[9].textContent.trim();
            document.getElementById("editTipoExperiencia").value = row.children[10].textContent.trim();
            document.getElementById("editCalcao").value = row.children[11].textContent.trim();
            document.getElementById("editObservacao").value = row.children[12].textContent.trim();

            const modal = new bootstrap.Modal(document.getElementById("modalEditar"));
            modal.show();
        });
    });

    document.getElementById("formEditarReserva")?.addEventListener("submit", async function (e) {
        e.preventDefault();

        const data = {
            Id: document.getElementById("editId").value,
            Data: document.getElementById("editData").value ? new Date(document.getElementById("editData").value) : null,
            HorarioChegada: document.getElementById("editHorario").value,
            Tipo: document.getElementById("editTipo").value,
            QuantidadeAdultos: parseInt(document.getElementById("editQuantidadeAdultos").value, 10),
            QuantidadeCriancas: parseInt(document.getElementById("editQuantidadeCriancas").value, 10),
            QuantidadeBebes: parseInt(document.getElementById("editQuantidadeBebes").value, 10),
            Nome: document.getElementById("editNome").value,
            Telefone: document.getElementById("editTelefone").value,
            Status: document.getElementById("editStatus").value,
            TipoExperiencia: document.getElementById("editTipoExperiencia").value,
            Calcao: parseFloat(document.getElementById("editCalcao").value.replace(',', '.')) || 0,
            Observacao: document.getElementById("editObservacao").value
        };

        const response = await fetch('/Reserva/Editar', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });

        if (response.ok) {
            alert('Reserva atualizada com sucesso!');
            location.reload();
        } else {
            alert('Erro ao atualizar reserva.');
        }
    });
}

document.addEventListener('DOMContentLoaded', () => {

    // Botão Exportar Excel
    document.getElementById('btnExportarExcel')?.addEventListener('click', () => {
        console.log('exportando...');
        window.location.href = '/Reserva/ExportarExcel';
    });


    // Encerrar reservas
    document.querySelector('#reservasList tbody')?.addEventListener('click', (e) => {
        const btn = e.target.closest('.btn-encerrar');
        if (!btn) return;
        const tr = btn.closest('tr');
        const id = tr?.getAttribute('data-id');
        if (id) encerrarReserva(id);
    });

    // Modal de edição
    iniciarModalEdicao();

    // Filtro ativo padrão
    if (!document.querySelector('.btn-filtro.btn-filtro-active')) setFiltroAtivo('todos');

    // Inicializa
    filtrarEAtualizar();

});