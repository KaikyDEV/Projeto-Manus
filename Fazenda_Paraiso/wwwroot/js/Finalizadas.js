document.addEventListener("DOMContentLoaded", function () {
    const termoInput = document.getElementById("termo");
    const dataInput = document.getElementById("data");
    const limparBtn = document.getElementById("limpar");
    const tabela = document.getElementById("tabelaFinalizadas");

    let delayTimer;

    termoInput.addEventListener("input", function () {
        clearTimeout(delayTimer);
        delayTimer = setTimeout(buscarReservas, 300);
    });

    dataInput.addEventListener("change", buscarReservas);

    limparBtn.addEventListener("click", () => {
        termoInput.value = "";
        dataInput.value = "";
        buscarReservas();
    });

    async function buscarReservas() {
        const termo = termoInput.value.trim();
        const data = dataInput.value;

        let url = `/Reserva/BuscarFinalizadas?`;
        if (termo) url += `termo=${encodeURIComponent(termo)}&`;
        if (data) url += `data=${encodeURIComponent(data)}`;

        try {
            const resposta = await fetch(url);
            const reservas = await resposta.json();
            atualizarTabela(reservas);
        } catch (erro) {
            console.error("Erro ao buscar reservas:", erro);
        }
    }

    function atualizarTabela(reservas) {
        tabela.innerHTML = "";

        if (!reservas || reservas.length === 0) {
            tabela.innerHTML = `<tr><td colspan="14" class="text-muted text-center">Nenhuma reserva encontrada.</td></tr>`;
            return;
        }

        reservas.forEach(r => {
            tabela.innerHTML += `
                <tr>
                    <td class="fw-bold">${r.id}</td>
                    <td>${r.data}</td>
                    <td>${r.horarioChegada ?? ""}</td>
                    <td>${r.tipo}</td>
                    <td>${r.quantidadeAdultos}</td>
                    <td>${r.quantidadeCriancas}</td>
                    <td>${r.quantidadeBebes}</td>
                    <td>${r.nome}</td>
                    <td>${r.telefone}</td>
                    <td>${r.status}</td>
                    <td>${r.tipoExperiencia}</td>
                    <td>${r.calcao}</td>
                    <td>${r.observacao ?? ""}</td>
                    <td>${r.dataCriacao}</td>
                </tr>
            `;
        });
    }
});