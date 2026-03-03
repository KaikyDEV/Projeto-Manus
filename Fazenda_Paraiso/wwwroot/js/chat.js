// ======================================
// 🔵 VARIÁVEIS GLOBAIS
// ======================================
let contatoAtual = null;
let historico = {};
let contatosCache = {};
let contatosOriginais = [];
let pesquisaTimeout = null;
const mensagensProcessadas = new Set();
let sessaoChatAtual = 0;
let ultimoTermoPesquisa = '';
let NOME_ATENDENTE_FIXO = null;
let notificacoes = {};
let totalNaoLidas = 0;

// ======================================
// 🔒 SCROLL
// ======================================
if ('scrollRestoration' in history) history.scrollRestoration = 'manual';


const fallbackNomes = {
    'erikasferraz@gmail.com': 'Erika',
    'sintaxsphere@gmail.com': 'Kaiky',
    'duarte2201@gmail.com': 'Zilda',
    'kskarinasantos4@gmail.com': 'Karina',
    'kaikysantosdasilva38@gmail.com': 'Kaiky',
    'buenocesar1234@hotmail.com': 'César'
};


document.addEventListener('DOMContentLoaded', () => {
    try {
        if (typeof usuarioLogado === 'string') {
            const nome = usuarioLogado.trim();

            if (
                nome &&
                !nome.includes('@') &&
                nome.toLowerCase() !== 'atendente'
            ) {
                NOME_ATENDENTE_FIXO = nome;
                localStorage.setItem('nomeAtendente', nome);
            }
        }

        // 🔐 fallback persistente
        if (!NOME_ATENDENTE_FIXO) {
            const salvo = localStorage.getItem('nomeAtendente');
            if (salvo) NOME_ATENDENTE_FIXO = salvo;
        }

        console.log('👤 Atendente fixo:', NOME_ATENDENTE_FIXO);

    } catch (e) {
        console.warn('Falha ao inicializar nome do atendente', e);
    }
});


function ordenarListaPorNotificacao() {
    if (!contatosOriginais?.length) return;

    contatosOriginais.sort((a, b) => {
        const aId = obterChatIdCanonico(a.id);
        const bId = obterChatIdCanonico(b.id);

        const aUnread = notificacoes[aId]?.qtd || 0;
        const bUnread = notificacoes[bId]?.qtd || 0;

        if (aUnread > 0 && bUnread === 0) return -1;
        if (aUnread === 0 && bUnread > 0) return 1;

        return 0;
    });
}


async function sincronizarUnreadServidor() {
    try {
        const res = await fetch('/api/waha/unread-notifications');
        if (!res.ok) return;

        const data = await res.json();

        // 🔥 PRIMEIRO carrega o localStorage
        carregarNotificacoesPersistidas();

        data.forEach(c => {
            if (c.unreadCount > 0) {
                const chatIdCanonico = obterChatIdCanonico(c.id);

                const atual = notificacoes[chatIdCanonico]?.qtd || 0;

                // 🔥 SEMPRE mantém o MAIOR valor
                notificacoes[chatIdCanonico] = {
                    qtd: Math.max(atual, c.unreadCount),
                    lastTimestamp: Date.now()
                };
            }
        });

        totalNaoLidas = Object.values(notificacoes)
            .reduce((acc, val) => acc + (val.qtd || 0), 0);

        salvarNotificacoesPersistidas();
        aplicarNotificacoesNaLista();
        atualizarBadgeGlobal();

        console.log('✅ UNREAD sincronizado corretamente');

    } catch (err) {
        console.error('Erro ao sincronizar unread do servidor:', err);
    }
}

async function zerarNotificacaoChatServidor(chatIdCanonico) {
    try {
        await fetch(`/api/waha/unread/zerar?chatId=${encodeURIComponent(chatIdCanonico)}`, {
            method: 'POST'
        });

        // Atualiza frontend local
        const qtd = notificacoes[chatIdCanonico]?.qtd || 0;
        totalNaoLidas -= qtd;
        delete notificacoes[chatIdCanonico];

        salvarNotificacoesPersistidas();
        atualizarBadgeGlobal();
    } catch (err) {
        console.error('Erro ao zerar notificacao no servidor:', err);
    }
}

async function inicializarNotificacoes() {

    // 🔥 PRIMEIRO carrega do localStorage
    carregarNotificacoesPersistidas();

    // 🔥 Depois aplica visualmente
    aplicarNotificacoesNaLista();

    // 🔥 Se não tiver nada salvo, busca do servidor
    if (!Object.keys(notificacoes).length) {
        await sincronizarUnreadServidor();
    }

    atualizarBadgeGlobal();
}

async function aplicarNotificacoesNaLista() {
    Object.entries(notificacoes).forEach(([chatId, qtd]) => {
        marcarBadgeContato(chatId, qtd.qtd || 0);
    });

   // ordenarListaPorNotificacao(); // 🔥 ESSA LINHA É A CHAVE

    atualizarBadgeGlobal();

    console.log("Qtd LI encontrados:", document.querySelectorAll('#listaContatos li').length);

}

function getChatKey(chatId) {
    if (!chatId) return null;
    return chatId.split('@')[0]; // sempre só o número
}

function carregarNotificacoesPersistidas() {
    try {
        const salvo = localStorage.getItem('notificacoes');
        console.log('📦 localStorage bruto:', salvo);

        notificacoes = JSON.parse(salvo || '{}');

        console.log('📦 notificacoes carregadas:', notificacoes);

        totalNaoLidas = Object.values(notificacoes)
            .reduce((acc, v) => acc + (v.qtd || 0), 0);
    } catch {
        notificacoes = {};
        totalNaoLidas = 0;
    }
}

function salvarNotificacoesPersistidas() {
    localStorage.setItem('notificacoes', JSON.stringify(notificacoes));
}

function atualizarBadgeGlobal() {
    const badge = document.getElementById('badge-notificacao');
    if (!badge) return;

    badge.innerText = totalNaoLidas;
    badge.style.display = totalNaoLidas > 0 ? 'flex' : 'none';
}

function montarMensagemComAtendente(texto) {
    if (!texto) return texto;

    // evita duplicação
    if (/^\*Atendente\b.*?:\*/i.test(texto.trim())) {
        return texto;
    }

    let nome = NOME_ATENDENTE_FIXO;

    // fallback por e-mail
    if (!nome) {
        const email = localStorage.getItem('usuarioEmail') || '';
        nome = fallbackNomes[email] || null;
    }

    const prefixo = nome
        ? `*Atendente ${nome}:*`
        : `*Atendente:*`;

    return `${prefixo} ${texto}`;
}
function preencherMensagemInicial() {
    const input = document.getElementById('inputMensagem');
    if (!input) return;

    input.value = ''; // 🔥 nunca escreve prefixo aqui
    input.focus();
}

function normalizarNumeroFlex(numero) {
    if (!numero) return '';

    const limpo = numero.replace(/\D/g, '');

    // retorna versões possíveis para comparação
    return [
        limpo,
        limpo.slice(-11), // celular BR completo
        limpo.slice(-10), // sem DDD 9
        limpo.slice(-9),  // só celular
        limpo.slice(-8)   // fixo
    ].filter(v => v.length >= 8);
}

function normalizarNumeroSimples(texto) {
    if (!texto) return '';
    return texto.replace(/\D/g, '');
}

function formatarDataHora(timestamp) {
    if (!timestamp) return '';

    // aceita segundos ou milissegundos
    const date =
        timestamp > 9999999999
            ? new Date(timestamp)
            : new Date(timestamp * 1000);

    const dia = String(date.getDate()).padStart(2, '0');
    const mes = String(date.getMonth() + 1).padStart(2, '0');
    const ano = date.getFullYear();

    const hora = String(date.getHours()).padStart(2, '0');
    const min = String(date.getMinutes()).padStart(2, '0');

    return `${dia}/${mes}/${ano} ${hora}:${min}`;
}


// ======================================
// 📥 PRÉ-CARGA DE HISTÓRICO (BUSCA)
// ======================================
async function preloadHistoricoParaPesquisa() {
    for (const c of contatosOriginais) {
        const chatId = resolverChatId(c.id).historico;

        if (!chatId) continue;
        if (historico[chatId]?.length) continue;

        try {
            const res = await fetch(
                `/api/waha/mensagens?chatId=${encodeURIComponent(chatId)}&limit=30`
            );

            if (!res.ok) continue;

            const msgs = await res.json();

            historico[chatId] = msgs.map(m => ({
                texto: m.body || ''
            }));

        } catch (e) {
            console.warn('Erro preload histórico', chatId);
        }
    }
}

function conversaContemTermo(chatIdCanonico, termoOriginal) {
    if (!historico[chatIdCanonico]) return false;

    const termoLower = termoOriginal.toLowerCase().trim();
    const termoNumerico = normalizarNumeroSimples(termoOriginal);

    return historico[chatIdCanonico].some(m => {
        const texto = (m.texto || '').toLowerCase();

        // 🔎 1️⃣ MATCH NORMAL (texto)
        if (texto.includes(termoLower)) {
            return true;
        }

        // 🔎 2️⃣ MATCH NUMÉRICO SEM LIMITE MÍNIMO
        if (termoNumerico.length > 0) {
            const textoNumerico = normalizarNumeroSimples(texto);
            return textoNumerico.includes(termoNumerico);
        }

        return false;
    });
}

// ======================================
// 🔵 ID CANÔNICO (BASE DO SISTEMA)
// ======================================
function obterIdCanonicoNumero(chatId) {
    if (!chatId) return null;

    const resolvido = resolverChatId(chatId);

    // 🔒 Grupo permanece igual
    if (resolvido.tipo === 'grupo') {
        return resolvido.historico;
    }

    // 🔥 NÃO ALTERA SUFIXO
    return resolvido.historico;
}

// ======================================
// 🔵 RESOLVER CENTRAL DE CHATID
// ======================================
function resolverChatId(chatId) {
    if (!chatId) {
        return { tipo: 'invalido', historico: null, envio: null };
    }

    // 🔥 SANITIZA chatId ANTES de qualquer lógica
    chatId = chatId
        .replace('@g.us@c.us', '@g.us')
        .replace('@c.us@c.us', '@c.us');

    // 👥 GRUPO
    if (chatId.endsWith('@g.us')) {
        return {
            tipo: 'grupo',
            historico: chatId,
            envio: chatId
        };
    }

    // 👤 CONTATO NÃO SALVO (@lid)
    if (chatId.endsWith('@lid')) {
        return {
            tipo: 'contato-lid',
            historico: chatId,
            envio: chatId // ✅ mantém @lid
        };
    }

    // 👤 CONTATO SALVO (@c.us)
    if (chatId.endsWith('@c.us')) {
        return {
            tipo: 'contato',
            historico: chatId,
            envio: chatId
        };
    }

    // 📞 NÚMERO PURO
    if (/^\d+$/.test(chatId)) {
        return {
            tipo: 'contato',
            historico: chatId + '@c.us',
            envio: chatId + '@c.us'
        };
    }

    // fallback
    return {
        tipo: 'desconhecido',
        historico: chatId,
        envio: chatId
    };
}

function obterNumeroPesquisavel(chat) {
    if (!chat?.id) return '';

    const resolvido = resolverChatId(chat.id);
    return normalizarNumeroParaPesquisa(resolvido.historico);
}

function normalizarChatIdParaCUs(chatId) {
    if (!chatId) return chatId;

    // 🔒 GRUPO → RETORNA IMEDIATAMENTE
    if (chatId.endsWith('@g.us')) {
        return chatId;
    }

    // 🔒 REMOVE QUALQUER SUFIXO ANTES DE NORMALIZAR
    return chatId
        .replace('@lid', '')
        .replace('@c.us', '') + '@c.us';
}

function normalizarChatIdParaLid(chatId) {
    if (!chatId) return chatId;

    // 🔒 GRUPO → NUNCA CONVERTE
    if (chatId.endsWith('@g.us')) {
        return chatId;
    }

    if (chatId.endsWith('@lid')) return chatId;

    if (chatId.endsWith('@c.us')) {
        return chatId.replace('@c.us', '@lid');
    }

    return chatId;
}
function scrollParaUltimaMensagem() {
    const div = document.getElementById('mensagens');
    if (!div) return;
    requestAnimationFrame(() => div.scrollTop = div.scrollHeight);
}

// ======================================
// 🔵 TIPO DE MENSAGEM
// ======================================
function resolverTipoMensagem(m) {
    if (m?.hasMedia && m.media?.mimetype) {
        if (m.media.mimetype.startsWith('audio')) return 'audio';
        if (m.media.mimetype.startsWith('image')) return 'image';
        if (m.media.mimetype.startsWith('video')) return 'video';
        if (m.media.mimetype === 'application/pdf') return 'document';
    }
    return 'chat';
}

// ======================================
// 🔵 SIGNALR
// ======================================

function obterChatIdCanonico(chatId) {
    return obterIdCanonicoNumero(chatId);
}

function moverContatoParaTopo(chatId) {
    const lista = document.getElementById("listaContatos");
    if (!lista) return;

    const chatIdCanonico = obterChatIdCanonico(chatId);
    if (!chatIdCanonico) return;

    const contato = lista.querySelector(
        `li[data-id="${chatIdCanonico}"]`
    );

    if (!contato) return;

    lista.prepend(contato);
}


function atualizarPreviewMensagem(msg) {
    const chatIdCanonico = obterChatIdCanonico(msg.chatId);
    if (!chatIdCanonico) return;

    const contato = document.querySelector(
        `li[data-id="${chatIdCanonico}"]`
    );

    if (!contato) return;

    const preview = contato.querySelector(".contato-preview");

    if (!preview) return;

    if (msg.body) {
        preview.textContent = msg.body;
    }
    else if (msg.hasMedia && msg.media?.mimetype?.startsWith('audio')) {
        preview.textContent = '🎤 Áudio';
    }
    else if (msg.hasMedia && msg.media?.mimetype?.startsWith('image')) {
        preview.textContent = '🖼️ Imagem';
    }
    else if (msg.hasMedia && msg.media?.mimetype) {
        preview.textContent = '📎 Arquivo';
    }
    else if (msg.hasMedia && msg.media?.mimetype?.startsWith('video')) {
        previewText = '🎥 Vídeo';
    }
    else {
        preview.textContent = 'Nova mensagem';
    }
}

function subirContatoParaTopo(chatId) {
    const chatIdCanonico = obterChatIdCanonico(chatId);
    if (!chatIdCanonico) return;

    // 🔹 Atualiza a fonte de verdade (array base)
    const index = contatosOriginais.findIndex(c =>
        resolverChatId(c.id).historico === chatIdCanonico
    );

    if (index > -1) {
        const [contato] = contatosOriginais.splice(index, 1);
        contatosOriginais.unshift(contato);
    }

    // 🔹 Atualiza o DOM (VISUAL)
    const lista = document.getElementById('listaContatos');
    if (!lista) return;

    const li = lista.querySelector(`li[data-id="${chatIdCanonico}"]`);
    if (!li) return;

    lista.prepend(li); 
}

function gerarUniqueId(msg) {
    // remove @c.us duplicado
    const chatIdNorm = msg.chatId?.replace(/@g\.us@c\.us$/, '@g.us') || '';
    return msg.id || msg.messageId || `${chatIdNorm}-${msg.timestamp || ''}-${msg.body || ''}`;
}

const connection = new signalR.HubConnectionBuilder()
    .withUrl('/atendimentoHub')
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .configureLogging(signalR.LogLevel.Information)
    .build();

connection.on("NovaMensagemCliente", msg => {
    console.log("🔥 SIGNALR RECEBIDO:", msg); // 👈 COLOQUE AQUI
    if (!msg || !msg.chatId) return;

    const chatIdCanonico = obterChatIdCanonico(msg.chatId);

    subirContatoParaTopo(chatIdCanonico);
    
    // 🔔 Incrementa notificações mesmo com chat fechado
    if (msg.incrementarNotificacao) {
        const agora = Date.now();
        if (!notificacoes[chatIdCanonico] || (notificacoes[chatIdCanonico].lastTimestamp || 0) < agora) {
            notificacoes[chatIdCanonico] = {
                qtd: (notificacoes[chatIdCanonico]?.qtd || 0) + 1,
                lastTimestamp: agora
            };
            totalNaoLidas++;
        }

        salvarNotificacoesPersistidas();
        marcarBadgeContato(chatIdCanonico, notificacoes[chatIdCanonico].qtd);
        atualizarBadgeGlobal();
    }

    // Se o chat atual estiver aberto, renderiza direto
    if (chatIdCanonico === obterChatIdCanonico(contatoAtual)) {
        zerarNotificacaoChat(chatIdCanonico);
    }

    // Atualiza preview da lista
    const li = document.querySelector(`#listaContatos li[data-id="${chatIdCanonico}"]`);
    if (li) {
        let previewText = '';

        if (msg.hasMedia && msg.media?.mimetype?.startsWith('audio')) {
            previewText = '🎵 Áudio';
        }
        else if (msg.hasMedia && msg.media?.mimetype?.startsWith('image')) {
            previewText = '🖼️ Imagem';
        }
        else if (msg.hasMedia && msg.media?.mimetype?.startsWith('video')) {
            previewText = '🎥 Vídeo';
        }
        else if (msg.hasMedia) {
            previewText = '📎 Arquivo';
        }
        else {
            previewText = msg.body || '';
        }

        const preview = li.querySelector(".contato-preview");
        if (preview) preview.textContent = previewText;
    }

    const uniqueId = gerarUniqueId(msg);

    if (mensagensProcessadas.has(uniqueId)) {
        console.log('⛔ Mensagem ignorada (duplicada):', uniqueId);
        return;
    }

    mensagensProcessadas.add(uniqueId);

    // Adiciona ao histórico
    if (!historico[chatIdCanonico]) historico[chatIdCanonico] = [];
    historico[chatIdCanonico].push({
        texto: msg.body,
        tipo: msg.fromMe ? 'enviada' : 'recebida',
        meta: {
            type: resolverTipoMensagem(msg),
            mediaUrl: msg.media?.url || null
        }
    });

    // 🔥 Se o chat está aberto, SEMPRE renderiza (inclusive robô)
    if (obterChatIdCanonico(contatoAtual) === chatIdCanonico) {

        adicionarMensagem(
            msg.body || '',
            msg.fromMe ? 'enviada' : 'recebida',
            {
                type: resolverTipoMensagem(msg),
                mediaUrl: msg.media?.url || null
            }
        );

        scrollParaUltimaMensagem();
    }
});


//function processarMensagemTempoReal(msg) {
//    if (!msg || !msg.chatId) return;

//    const chatIdCanonico = obterChatIdCanonico(msg.chatId);
//    if (!chatIdCanonico) return;



//    atualizarPreviewMensagem(msg);

//    const uniqueId =
//        msg.id ||
//        msg.messageId ||
//        `${chatIdCanonico}-${msg.timestamp || ''}-${Math.random().toString(36).substring(2, 9)}`;

//    if (mensagensProcessadas.has(uniqueId)) return;
//    mensagensProcessadas.add(uniqueId);

//    if (!historico[chatIdCanonico]) historico[chatIdCanonico] = [];

//    historico[chatIdCanonico].push({
//        texto: msg.body,
//        tipo: msg.fromBot ? 'recebida' : (msg.fromMe ? 'enviada' : 'recebida'),
//        meta: {
//            type: resolverTipoMensagem(msg),
//            mediaUrl: msg.media?.url || null
//        }
//    });

//    if (chatIdCanonico === obterChatIdCanonico(contatoAtual)) {
//        adicionarMensagem(
//            msg.body || '',
//            msg.fromBot ? 'recebida' : (msg.fromMe ? 'enviada' : 'recebida'),
//            msg.fromMe ? 'enviada' : 'recebida',
//            {
//                type: resolverTipoMensagem(msg),
//                mediaUrl: msg.media?.url || null
//            }
//        );
//        scrollParaUltimaMensagem();
//        return;
//    }

//    subirContatoParaTopo(msg.chatId);
//}

function normalizarNumeroParaPesquisa(id) {
    if (!id) return '';

    return id
        .replace('@c.us', '')
        .replace('@lid', '')
        .replace('@g.us', '')
        .replace(/\D/g, ''); // só números
}

// ======================================
// 🔵 PESQUISA (SEM QUEBRAR LISTA)
// ======================================

document.getElementById('pesquisaContato').addEventListener('input', function () {
    const termoOriginal = this.value.trim();
    const termoLower = termoOriginal.toLowerCase();
    const termoNumero = termoOriginal.replace(/\D/g, '');

    ultimoTermoPesquisa = termoLower;

    clearTimeout(pesquisaTimeout);

    pesquisaTimeout = setTimeout(() => {

        if (!termoOriginal) {
            renderizarListaContatos(contatosOriginais);
            return;
        }

        const filtrados = contatosOriginais.filter(c => {

            const nome = (c.nome || c.name || '').toLowerCase();
            const matchNome = nome.includes(termoLower);

            const chatIdHistorico = resolverChatId(c.id).historico;
            const numeroContatoNormalizado = normalizarNumeroParaPesquisa(chatIdHistorico);
            const termoNumeroNormalizado = termoOriginal.replace(/\D/g, '');

            const matchNumero =
                termoNumeroNormalizado.length > 0 &&
                (
                    numeroContatoNormalizado.includes(termoNumeroNormalizado) ||
                    numeroContatoNormalizado.replace(/^55/, '').includes(termoNumeroNormalizado)
                );


            const matchConversa =
                conversaContemTermo(chatIdHistorico, termoOriginal);

            return matchNome || matchNumero || matchConversa;
        });

        renderizarListaContatos(filtrados, true);

    }, 300);
});

function destacarMensagensPesquisadas() {
    if (!ultimoTermoPesquisa) return;

    const termoNumerico = normalizarTextoBusca(ultimoTermoPesquisa);
    const termoLower = ultimoTermoPesquisa.toLowerCase();

    const mensagens = document.querySelectorAll('#mensagens .msg');
    let primeira = null;

    mensagens.forEach(msg => {
        msg.classList.remove('msg-destaque');

        const texto = msg.innerText || '';

        const matchTexto = texto.toLowerCase().includes(termoLower);
        const matchNumero =
            termoNumerico &&
            normalizarTextoBusca(texto).includes(termoNumerico);

        if (matchTexto || matchNumero) {
            msg.classList.add('msg-destaque');
            if (!primeira) primeira = msg;
        }
    });

    if (primeira) {
        primeira.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
}

// ======================================
// 🔵 RENDERIZAR LISTA
// ======================================
function renderizarListaContatos(lista, isPesquisa = false) {
    const ul = document.getElementById('listaContatos');
    ul.innerHTML = '';

    lista.forEach(chat => {
        if (!chat?.id) return;

        // 🔒 Padroniza SEMPRE para c.us
        const chatResolvido = resolverChatId(chat.id);
        const chatIdFinal = chatResolvido.historico;

        // mantém cache principal
        if (!isPesquisa) contatosCache[chatIdFinal] = chat;

        if (!historico[chatIdFinal]) historico[chatIdFinal] = [];

        const li = document.createElement('li');
        const idCanonico = obterIdCanonicoNumero(chat.id);
        li.dataset.id = idCanonico;
        li.style.display = 'flex';
        li.style.gap = '10px';
        li.style.cursor = 'pointer';

        const img = document.createElement('img');
        img.src = chat.picture || '/img/default-user.png';
        img.style.width = '40px';
        img.style.height = '40px';
        img.style.borderRadius = '50%';

        const info = document.createElement('div');
        info.className = 'contato-info';

        const nome = document.createElement('div');
        nome.className = 'contato-nome';

        // 🔥 prioridade: nome salvo → name → chatId (@c.us ou @lid)
        const chatIdExibicao = resolverChatId(chat.id).historico;
        nome.innerText = chat.nome || chat.name || chatIdExibicao;


        const preview = document.createElement('div');
        preview.className = 'contato-preview';
        preview.innerText =
            chat.origem === 'salvo'
                ? 'Contato salvo'
                : (chat.lastMessage?.body || '').replace(/\n/g, ' ');

        info.appendChild(nome);
        info.appendChild(preview);

        li.appendChild(img);
        li.appendChild(info);

        // 🔥 Abre chat SEMPRE com c.us
        li.onclick = () => {
            window.__acaoHumanaAbrindoChat = true;
            abrirChat(chatIdFinal, nome.innerText);
        };

        ul.appendChild(li);

    });
    aplicarNotificacoesNaLista();
    
}


// ======================================
// 🔵 CARREGAR CONTATOS (BASE)
// ======================================
async function carregarContatos() {
    try {
        console.log("🔄 Carregando contatos...");
        const res = await fetch('/api/waha/contatos');

        if (!res.ok) {
            const text = await res.text();
            console.error("❌ Falha ao carregar contatos:", res.status, text);
            throw new Error('Erro ao carregar contatos');
        }

        const data = await res.json();

        contatosOriginais = data;
        renderizarListaContatos(data);

        // 🔥 AGORA ESPERA TERMINAR
        await preloadHistoricoParaPesquisa();

    } catch (err) {
        console.error("❌ Erro carregarContatos()", err);
    }
}


function tipoChat(chatId) {
    if (!chatId) return null;
    if (chatId.endsWith('@c.us')) return 'contato';
    if (chatId.endsWith('@lid')) return 'contato-lid';
    if (chatId.endsWith('@g.us')) return 'grupo';
    return 'desconhecido';
}


function criarMensagemElemento(m) {
    const msg = document.createElement('div');
    msg.className = `msg ${m.fromMe ? 'enviada' : 'recebida'}`;

    const conteudo = document.createElement('div');
    conteudo.className = 'msg-conteudo';

    const tipo = resolverTipoMensagem(m);

    if (!tipo || tipo === 'chat') {
        conteudo.innerText = m.body || '';
    } else if (tipo === 'image' && m.media?.url) {
        const img = document.createElement('img');
        img.src = `/api/waha/media?url=${encodeURIComponent(m.media.url)}`;
        img.alt = 'Imagem';
        img.loading = 'lazy';
        img.className = 'msg-image';
        img.style.maxWidth = '220px';
        img.style.borderRadius = '8px';
        img.style.cursor = 'pointer';

        // 🔍 clique para abrir em tamanho real
        img.onclick = () => {
            window.open(img.src, '_blank');
        };

        msg.appendChild(img);
    } else if (tipo === 'audio' && m.media?.url) {
        const audio = document.createElement('audio');
        audio.controls = true;
        audio.preload = 'metadata';

        const source = document.createElement('source');
        source.src = `/api/waha/media?url=${encodeURIComponent(m.media.url)}`;
        source.type = 'audio/ogg';

        audio.appendChild(source);
        msg.appendChild(audio);
    } else if (tipo === 'document' && m.media?.url) {
        const docLink = document.createElement('a');
        docLink.href = `/api/waha/media?url=${encodeURIComponent(m.media.url)}`;
        docLink.target = '_blank';
        docLink.rel = 'noopener';

        docLink.style.display = 'flex';
        docLink.style.alignItems = 'center';
        docLink.style.gap = '8px';
        docLink.style.padding = '6px';
        docLink.style.border = '1px solid #ccc';
        docLink.style.borderRadius = '6px';
        docLink.style.background = '#f9f9f9';

        const icon = document.createElement('span');
        icon.innerText = '📄';
        icon.style.fontSize = '18px';

        const nomeArquivo = document.createElement('span');
        nomeArquivo.innerText = m.media.fileName || 'Documento';
        nomeArquivo.style.fontWeight = '500';

        docLink.appendChild(icon);
        docLink.appendChild(nomeArquivo);
        msg.appendChild(docLink);
    } else if (tipo === 'video' && m.media?.url) {
        const video = document.createElement('video');
        video.controls = true;
        video.preload = 'metadata';
        video.style.maxWidth = '260px';
        video.style.borderRadius = '10px';

        const source = document.createElement('source');
        source.src = `/api/waha/media?url=${encodeURIComponent(m.media.url)}`;
        source.type = m.media.mimetype || 'video/mp4';

        video.appendChild(source);
        msg.appendChild(video);

        if (m.body) {
            const legenda = document.createElement('div');
            legenda.innerText = m.body;
            legenda.style.marginTop = '4px';
            msg.appendChild(legenda);
        }
    } else {
        msg.innerText = m.body || '';
    }

    // 🕒 DATA + HORA
    const time = document.createElement('div');
    time.className = 'msg-time';
    time.innerText = formatarDataHora(m.timestamp || m.timestampMs);

    msg.appendChild(conteudo);
    msg.appendChild(time);

    return msg;
}


// 🔔 Função para limpar badge e notificação de um contato
function limparNotificacao(chatId) {
    const chatIdCanonico = obterChatIdCanonico(chatId);
    const li = document.querySelector(`#listaContatos li[data-id='${chatIdCanonico}']`);
    if (!li) return;
    li.classList.remove('notificacao');
    const badge = li.querySelector('.unread-badge');
    if (badge) badge.remove();
}

function normalizarTextoBusca(texto) {
    if (!texto) return '';

    return texto
        .toLowerCase()
        .normalize('NFD')                 // remove acentos
        .replace(/[\u0300-\u036f]/g, '')
        .replace(/\D/g, '');              // 🔥 mantém SÓ números
}


function zerarNotificacaoChat(chatIdCanonico) {
    if (!notificacoes[chatIdCanonico]) return;

    totalNaoLidas -= notificacoes[chatIdCanonico].qtd;
    delete notificacoes[chatIdCanonico];

    salvarNotificacoesPersistidas();
    atualizarBadgeGlobal();

    const li = document.querySelector(`#listaContatos li[data-id='${chatIdCanonico}']`);
    if (!li) return;
    li.classList.remove('notificacao');
    const badge = li.querySelector('.unread-badge');
    if (badge) badge.remove();
}

// ======================================
// 🔵 ABRIR CHAT (OTIMIZADO)
// ======================================
async function abrirChat(chatId, nome) {
    const minhaSessao = ++sessaoChatAtual; // 🧠 sessão única deste chat
    const chatCanonico = obterChatIdCanonico(chatId);

    if (contatoAtual !== chatCanonico) {
        mensagensProcessadas.clear();
    }

    contatoAtual = chatCanonico;

    // 🔔 RESET LOCAL
    zerarNotificacaoChat(chatCanonico);

    // 🔔 RESET NO BACKEND (API)
    try {
        // 🔔 RESET NO BACKEND (APENAS SE FOI AÇÃO HUMANA)
        if (window.__acaoHumanaAbrindoChat === true) {
            await fetch(`/api/waha/clear-unread?chatId=${encodeURIComponent(chatCanonico)}`, {
                method: 'POST'
            });
        }
    } catch (err) {
        console.warn('Falha ao zerar notificações no backend:', err);
    }

    // 📡 SignalR
    try {
        await connection.invoke("RegistrarAtendimento", chatCanonico);
    } catch (e) {
        console.error("Erro SignalR:", e);
    }

    document.getElementById('numeroContato').innerText = chatId;
    document.getElementById('nomeContato').innerText = nome;

    const div = document.getElementById('mensagens');
    div.innerHTML = '';

    const chatResolvido = resolverChatId(chatId);
    const chatIdParaApi = chatResolvido.historico;

    // ⚡ 1️⃣ CARGA RÁPIDA
    try {
        const resFast = await fetch(
            `/api/waha/mensagens?chatId=${encodeURIComponent(chatIdParaApi)}&limit=20`
        );

        if (resFast.ok) {
            const mensagensFast = await resFast.json();
            if (sessaoChatAtual !== minhaSessao) return;

            mensagensFast
                .sort((a, b) => (a.timestamp || 0) - (b.timestamp || 0))
                .forEach(m => {
                    const uniqueId = gerarUniqueId(m);

                    if (mensagensProcessadas.has(uniqueId)) return;
                    mensagensProcessadas.add(uniqueId);

                    div.appendChild(criarMensagemElemento(m));
                });

            scrollParaUltimaMensagem();
        }
    } catch (e) {
        console.warn("Falha carga rápida:", e);
    }

    // 🐢 2️⃣ CARGA COMPLETA
    try {
        const resFull = await fetch(
            `/api/waha/mensagens?chatId=${encodeURIComponent(chatIdParaApi)}&limit=50`
        );
        if (!resFull.ok) return;

        const mensagens = await resFull.json();
        if (sessaoChatAtual !== minhaSessao) return;


        const fragment = document.createDocumentFragment();

        mensagens.forEach(m => {
            const uniqueId =
                m.id ||
                m.messageId ||
                `${chatIdCanonico}-${m.timestamp || ''}-${Math.random().toString(36).substring(2, 9)}`;

            if (mensagensProcessadas.has(uniqueId)) return;
            mensagensProcessadas.add(uniqueId);


            fragment.appendChild(criarMensagemElemento(m));
        });

        const scrollAntes = div.scrollHeight;
        if (div.firstChild) {
            div.insertBefore(fragment, div.firstChild);
        } else {
            div.appendChild(fragment);
        }

        const scrollDepois = div.scrollHeight;
        div.scrollTop += (scrollDepois - scrollAntes);

        setTimeout(destacarMensagensPesquisadas, 300);
        preencherMensagemInicial();

    } catch (err) {
        console.error('Erro histórico completo:', err);
    }
}

// ======================================
// 🔵 MENSAGEM
// ======================================
function adicionarMensagem(texto, tipo, meta = {}) {
    const div = document.getElementById('mensagens');
    const msg = document.createElement('div');

    msg.className = `msg ${tipo}`;

    // Texto simples (chat)
    if (!meta.type || meta.type === 'chat') {
        msg.innerText = texto || '';
    }

    // Imagem
    else if (meta.type === 'image') {
        if (!meta.mediaUrl) {
            msg.innerText = '[Imagem indisponível]';
        } else {
            const img = document.createElement('img');
            img.src = meta.mediaUrl;
            img.style.maxWidth = '260px';
            img.style.borderRadius = '10px';

            msg.appendChild(img);

            if (texto) {
                const legenda = document.createElement('div');
                legenda.innerText = texto;
                legenda.style.marginTop = '4px';
                msg.appendChild(legenda);
            }
        }
    }

    // Áudio
    else if (meta.type === 'audio' && meta.mediaUrl) {
        const audio = document.createElement('audio');
        audio.controls = true;
        audio.preload = 'metadata';
        audio.src = `/api/waha/media?url=${encodeURIComponent(meta.mediaUrl)}`;
        msg.appendChild(audio);
    }
    // Vídeo
    else if (meta.type === 'video' && meta.mediaUrl) {

        const video = document.createElement('video');
        video.controls = true;
        video.preload = 'metadata';
        video.style.maxWidth = '260px';
        video.style.borderRadius = '10px';

        video.src = `/api/waha/media?url=${encodeURIComponent(meta.mediaUrl)}`;

        msg.appendChild(video);

        if (texto) {
            const legenda = document.createElement('div');
            legenda.innerText = texto;
            legenda.style.marginTop = '4px';
            msg.appendChild(legenda);
        }
    }

    // Fallback
    else {
        msg.innerText = texto || '';
    }

    const time = document.createElement('div');
    time.className = 'msg-time';
    time.innerText = formatarDataHora(Date.now());

    msg.appendChild(time);

    div.appendChild(msg);
    scrollParaUltimaMensagem();
}

// ======================================
// 🔵 ENVIAR
// ======================================

document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('formMensagem');
    const input = document.getElementById('inputMensagem');

    async function enviarMensagem() {
        if (!contatoAtual) return;

        const input = document.getElementById('inputMensagem');
        const textoOriginal = input.value.trim();
        if (!textoOriginal) return;

        const texto = montarMensagemComAtendente(textoOriginal);
        if (!texto) return;
        input.value = '';

        try {
            const chat = resolverChatId(contatoAtual);
            console.log('CHAT ENVIO:', chat.envio); // deve mostrar @lid ou @c.us corretamente

            const response = await fetch('/api/waha/enviar', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    chatId: chat.envio,
                    mensagem: texto
                })
            });

            console.log(`CHATID ${resolverChatId(contatoAtual)}`)

            if (!response.ok) throw new Error(await response.text());

            subirContatoParaTopo(contatoAtual);

            atualizarPreviewMensagem({
                chatId: contatoAtual,
                body: texto
            });

        } catch (err) {
            console.error('Erro ao enviar:', err);
            adicionarMensagem('❌ Falha ao enviar mensagem', 'erro', { type: 'system' });
        }
    }

    // intercepta submit do form (Enter ou botão)
    form.addEventListener('submit', (e) => {
        e.preventDefault(); // previne reload da página
        enviarMensagem();
    });

    // opcional: Shift+Enter não envia, permite nova linha (para textarea futura)
    input.addEventListener('keydown', (e) => {
        if (e.key === 'Enter' && e.shiftKey) {
            e.stopPropagation(); // evita envio acidental
        }
    });
});

function marcarBadgeContato(chatIdCanonico, quantidade) {
    const li = document.querySelector(`#listaContatos li[data-id='${chatIdCanonico}']`);
    if (!li) return;

    let badge = li.querySelector('.unread-badge');
    if (!badge) {
        badge = document.createElement('span');
        badge.className = 'unread-badge';
        li.appendChild(badge);
    }

    badge.textContent = quantidade;
    li.classList.add('notificacao');
}


async function sincronizarUnread() {
    try {
        const res = await fetch('/api/waha/unread-notifications');
        if (!res.ok) return;

        const data = await res.json();

        carregarNotificacoesPersistidas();

        data.forEach(c => {
            if (c.unreadCount > 0) {
                const chatIdCanonico = obterChatIdCanonico(c.id);

                const atual = notificacoes[chatIdCanonico]?.qtd || 0;

                notificacoes[chatIdCanonico] = {
                    qtd: Math.max(atual, c.unreadCount),
                    lastTimestamp: Date.now()
                };
            }
        });

        totalNaoLidas = Object.values(notificacoes)
            .reduce((acc, val) => acc + (val.qtd || 0), 0);

        salvarNotificacoesPersistidas();

        console.log('✅ UNREAD sincronizado corretamente');

    } catch (e) {
        console.warn('Erro ao sincronizar unread', e);
    }
}

// ======================================
// 🔵 INIT
// ======================================
// ⚡ chamada ao iniciar o sistema
document.addEventListener('DOMContentLoaded', async () => {
    try {
        await connection.start();

        await inicializarNotificacoes();  // 🔥 PRIMEIRO

        await carregarContatos();         // 🔥 DEPOIS (já renderiza com badge)

        console.table(notificacoes);

    } catch (err) {
        console.error(err);
    }
});
// ======================================
// 🔵 VERIFICAR STATUS DE BLOQUEIO
// ======================================
async function verificarStatusBloqueio(numero) {
    try {
        const response = await fetch(
            `/api/profile/check-block-status?number=${encodeURIComponent(numero)}`
        );

        const data = await response.json();

        const statusDiv = document.getElementById('statusBloqueio');
        const btnBloquear = document.getElementById('btnBloquear');
        const btnDesbloquear = document.getElementById('btnDesbloquear');

        if (data.isBlocked) {
            statusDiv.innerText = `Número está bloqueado por ${data.daysLeft} dias.`;
            btnBloquear.style.display = 'none';
            btnDesbloquear.style.display = 'inline-block';
        } else {
            statusDiv.innerText = 'Número não está bloqueado.';
            btnBloquear.style.display = 'inline-block';
            btnDesbloquear.style.display = 'none';
        }
    } catch (err) {
        console.error('Erro ao verificar status de bloqueio:', err);
    }
}

// ======================================
// 🔵 BLOQUEAR NÚMERO
// ======================================
document.getElementById('btnBloquear').addEventListener('click', async () => {
    const numero = document.getElementById('perfilNumero').innerText.trim();
    const dias = parseInt(document.getElementById('diasBloqueio').value);

    if (!numero || isNaN(dias) || dias <= 0) {
        alert('Número ou dias inválidos.');
        return;
    }

    try {
        const res = await fetch('/api/profile/block', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                Number: numero,
                Days: dias
            })
        });

        const result = await res.json();
        alert(result.message);

        verificarStatusBloqueio(numero);
    } catch (err) {
        console.error(err);
        alert('Erro ao bloquear o número.');
    }
});

// ======================================
// 🔵 DESBLOQUEAR NÚMERO
// ======================================
document.getElementById('btnDesbloquear').addEventListener('click', async () => {
    const numero = document.getElementById('perfilNumero').innerText.trim();

    try {
        const res = await fetch(
            `/api/profile/unblock?number=${encodeURIComponent(numero)}`,
            { method: 'POST' }
        );

        const result = await res.json();
        alert(result.message);

        verificarStatusBloqueio(numero);
    } catch (err) {
        console.error(err);
        alert('Erro ao desbloquear.');
    }
});


// ======================================
// 🔵 BOTÃO INICIAR CHAT COM ENVIO
// ======================================

async function enviarMensagemExterna() {
    if (!contatoAtual) return;

    const input = document.getElementById('inputMensagem');
    const textoOriginal = input.value.trim();
    if (!textoOriginal) return;

    const texto = montarMensagemComAtendente(textoOriginal);

    input.value = ''; // limpa o input

    console.log('contatoAtual:', contatoAtual, 'chat:', chat);

    try {
        const chat = resolverChatId(contatoAtual);

        if (!chat.envio) throw new Error('ChatId inválido para envio');

        // 🔹 Requisição para o sendText com X-Api-Key
        const response = await fetch('https://waha.srv1057464.hstgr.cloud/api/sendText', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'X-Api-Key': 'waha-plus-2026@prod'
            },
            body: JSON.stringify({
                session: 'default',          // sessão padrão
                chatId: chat.envio,          // chatId resolvido (@c.us ou @lid)
                text: texto                  // mensagem digitada
            })
        });

        if (!response.ok) throw new Error(await response.text());

        // ✅ renderiza imediatamente no chat
        adicionarMensagem(texto, 'enviada', { type: 'chat' });

    } catch (err) {
        console.error('Erro ao enviar:', err);
        adicionarMensagem('❌ Falha ao enviar mensagem', 'erro', { type: 'system' });
    }
}

document.getElementById('btnIniciarChat').addEventListener('click', async () => {
    const inputNumero = document.getElementById('inputNovoNumero');
    let numero = inputNumero.value.trim();
    if (!numero) return alert('Digite um número válido.');

    numero = numero.replace(/\D/g, '');
    if (numero.length < 8) return alert('Número muito curto.');

    // tenta os dois formatos de chatId
    const chatIdC = numero + '@c.us';
    const chatIdL = numero + '@lid';

    // Verifica se já existe no cache ou nos contatos originais
    let contato =
        contatosCache[chatIdC] ||
        contatosCache[chatIdL] ||
        contatosOriginais.find(c => {
            const resolved = resolverChatId(c.id);
            return resolved.historico === chatIdC || resolved.historico === chatIdL;
        });

    // Se não existe, cria temporário
    if (!contato) {
        contato = { id: chatIdC, name: numero, picture: '/img/default-user.png', origem: 'temporario' };
        contatosOriginais.unshift(contato);
        renderizarListaContatos(contatosOriginais);
    }

    // escolhe qual chatId usar (prioriza @c.us)
    const chatIdParaAbrir = contatosCache[chatIdC] || contato.id || chatIdC;

    abrirChat(chatIdParaAbrir, contato.name || numero);

    // 🔹 envia a primeira mensagem automaticamente via sendText
    const primeiraMensagem = montarMensagemComAtendente(
        "Olá! Iniciando atendimento."
    );
    try {
        await fetch('https://waha.srv1057464.hstgr.cloud/api/sendText', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'X-Api-Key': 'cef67404f02d4b58be925686bc0cc595'
            },
            body: JSON.stringify({
                session: 'default',
                chatId: chatIdParaAbrir,
                text: primeiraMensagem
            })
        });

        // adiciona a primeira mensagem na tela
        adicionarMensagem(primeiraMensagem, 'enviada', { type: 'chat' });
        inputNumero.value = '';
    } catch (err) {
        console.error('Erro ao iniciar chat:', err);
        alert('Falha ao iniciar chat. Veja console.');
    }
});


document.addEventListener('DOMContentLoaded', () => {
    const perfilDiv = document.getElementById('perfilContato');
    const chatHeader = document.querySelector('.chat-header');
    const fecharBtn = document.getElementById('fecharPerfil');

    if (!perfilDiv || !chatHeader || !fecharBtn) {
        console.warn('Perfil/Bloqueio: elementos não encontrados');
        return;
    }

    chatHeader.style.cursor = 'pointer';
    chatHeader.title = 'Clique para ver o perfil';

    let chat = null;

    // Abrir perfil ao clicar no header
    chatHeader.addEventListener('click', () => {
        if (!contatoAtual) return;

        chat = contatosCache[contatoAtual] ||
            contatosOriginais.find(c => obterIdCanonicoNumero(c.id) === contatoAtual);

        if (!chat) return;

        document.getElementById('perfilFoto').src =
            chat.picture || '/img/default-user.png';

        document.getElementById('perfilNome').innerText =
            chat.name || 'Contato';

        document.getElementById('perfilNumero').innerText = chat.id;

        perfilDiv.classList.add('ativo');

        if (typeof verificarStatusBloqueio === 'function') {
            verificarStatusBloqueio(chat.id);
        }

        if (typeof atualizarStatusAtendimento === 'function') {
            atualizarStatusAtendimento(chat.id);
        }
    });

    // Fechar perfil
    fecharBtn.addEventListener('click', () => {
        perfilDiv.classList.remove('ativo');
    });

    // Fechar perfil ao clicar fora
    document.addEventListener('click', (e) => {
        if (!perfilDiv.classList.contains('ativo')) return;
        if (perfilDiv.contains(e.target) || chatHeader.contains(e.target)) return;
        perfilDiv.classList.remove('ativo');
    });
});


async function atualizarStatusAtendimento(chatId) {
    const statusDiv = document.getElementById('statusAtendimento');
    const btnAssumir = document.getElementById('btnAssumir');
    const btnEncerrar = document.getElementById('btnEncerrar');

    btnAssumir.style.display = 'none';
    btnEncerrar.style.display = 'none';
    statusDiv.innerText = '';

    if (!chatId) return;

    try {

        const res = await fetch(`/api/atribuimento/ativo?chatId=${encodeURIComponent(chatId)}`);
        if (!res.ok) throw new Error(await res.text());

        const data = await res.json();

        // 🔹 agora sim a variável existe
        const usuario = data.usuario;
        const atribuidoEm = data.atribuidoEm;
        

        if (!usuario) {
            statusDiv.innerText = 'Nenhum atendimento ativo';
            btnAssumir.style.display = 'inline-block';
            return;
        }

        let dateStr = 'data inválida';
        if (atribuidoEm) {
            const date = new Date(atribuidoEm);
            if (!isNaN(date.getTime())) dateStr = date.toLocaleString();
        }

        statusDiv.innerText = `Assumido por: ${usuario} desde ${dateStr}`;

        // 👑 quem assumiu pode encerrar
        if (
            usuario &&
            usuarioEmailLogado &&
            usuario.toLowerCase() === usuarioEmailLogado.toLowerCase()
        ) {
            btnEncerrar.style.display = 'inline-block';
            btnAssumir.style.display = 'none';
        } else {
            // 🚫 outro atendente
            btnEncerrar.style.display = 'none';
            btnAssumir.style.display = 'none';
            statusDiv.innerText += ' (em atendimento por outro operador)';
        }

    } catch (err) {
        statusDiv.innerText = 'Erro ao obter status de atendimento';
        btnAssumir.style.display = 'inline-block';
        btnEncerrar.style.display = 'none';
    }
}

document.getElementById('btnAssumir').addEventListener('click', async () => {
    if (!contatoAtual) return alert('Nenhum chat selecionado.');

    try {
        const chatIdParaEnvio = resolverChatId(contatoAtual).envio;
        const res = await fetch('/api/atribuimento/assumir', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ ChatId: chatIdParaEnvio })
        });

        if (res.status === 409) {
            const data = await res.json();
            alert(data.message || 'Este chat já está sendo atendido.');
        } else if (!res.ok) {
            throw new Error(await res.text());
        } else {
            await atualizarStatusAtendimento(contatoAtual);
        }
    } catch (err) {
        console.error('Erro ao assumir atendimento:', err);
        alert('Falha ao assumir atendimento. Veja console.');
    }
});

document.getElementById('btnEncerrar').addEventListener('click', async () => {
    if (!contatoAtual) {
        alert('Nenhum chat selecionado.');
        return;
    }

    try {
        const chat = resolverChatId(contatoAtual);

        const res = await fetch('/api/atribuimento/encerrar', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                chatId: chat.envio // ✅ apenas o ChatId
            })
        });

        if (!res.ok) {
            const erro = await res.text();
            throw new Error(erro);
        }

        alert('Atendimento encerrado com sucesso.');
        await atualizarStatusAtendimento(contatoAtual);

    } catch (err) {
        console.error('Erro ao encerrar atendimento:', err);
        alert('Falha ao encerrar atendimento. Veja o console.');
    }
});

document.getElementById('btnImagem').addEventListener('click', () => {
    document.getElementById('inputImagem').click();
});

document.getElementById('inputImagem').addEventListener('change', async function () {
    if (!this.files.length || !contatoAtual) return;

    const file = this.files[0];
    const inputMensagem = document.getElementById('inputMensagem');
    const legendaTexto = inputMensagem.value || '';

    const reader = new FileReader();

    reader.onload = async (e) => {

        const isVideo = file.type.startsWith('video');

        // 🔹 Preview imediato
        adicionarMensagem(legendaTexto, 'enviada', {
            type: isVideo ? 'video' : 'image',
            mediaUrl: e.target.result
        });

        inputMensagem.value = '';

        try {
            const chat = resolverChatId(contatoAtual);

            const formData = new FormData();
            formData.append("imagem", file); // 🔥 nome exato
            formData.append('chatId', chat.envio);
            formData.append('arquivo', file);
            formData.append('legenda', legendaTexto);
            formData.append('tipo', isVideo ? 'video' : 'image');

            const endpoint = isVideo
                ? '/api/waha/enviar-video'
                : '/api/waha/enviar-imagem';

            const res = await fetch(endpoint, {
                method: 'POST',
                body: formData
            });

            if (!res.ok) throw new Error(await res.text());

            const data = await res.json();

            const divMensagens = document.getElementById('mensagens');

            if (isVideo) {
                const videos = divMensagens.querySelectorAll('.msg.enviada video');
                const ultimoVideo = videos[videos.length - 1];
                if (ultimoVideo && data.url) {
                    ultimoVideo.src = data.url;
                }
            } else {
                const imgs = divMensagens.querySelectorAll('.msg.enviada img');
                const ultimaImg = imgs[imgs.length - 1];
                if (ultimaImg && data.url) {
                    ultimaImg.src = data.url;
                }
            }

        } catch (err) {
            console.error('Erro ao enviar mídia:', err);
            adicionarMensagem('❌ Falha ao enviar mídia', 'erro', { type: 'system' });
        }
    };

    reader.readAsDataURL(file);
});

function enviarDocumentoWAHA(base64, nomeArquivo) {
    const chat = resolverChatId(contatoAtual);

    fetch('/api/waha/send-file', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            chatId: chat.envio,
            base64: base64,
            fileName: nomeArquivo,
            caption: document.getElementById('inputMensagem').value
        })
    });
}

document.addEventListener('DOMContentLoaded', () => {

    const btnDoc = document.getElementById('btnDocumento');
    const inputDoc = document.getElementById('inputDocumento');

    if (!btnDoc || !inputDoc) {
        console.warn('Botão de documento não encontrado');
        return;
    }

    btnDoc.addEventListener('click', () => {
        inputDoc.click();
    });

    inputDoc.addEventListener('change', function () {
        const file = this.files[0];
        if (!file || !contatoAtual) return;

        if (file.type !== 'application/pdf') {
            alert('Somente PDF permitido');
            return;
        }

        const reader = new FileReader();
        reader.onload = function () {
            const base64 = reader.result.split(',')[1];
            enviarDocumentoWAHA(base64, file.name);
        };  

        reader.readAsDataURL(file);
    });

});