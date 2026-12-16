// Cadastro de veículo: busca única e sugestões de marca, modelo, versão e motor.
// Sem JavaScript, os campos continuam aceitando o que for digitado.

const chave = (texto) => texto.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase().replace(/[^a-z0-9]/g, "");
const juntar = (...partes) => partes.filter(Boolean).join(", ");
const buscarJson = async (endereco, dados) => {
  const resposta = await fetch(`${endereco}?${new URLSearchParams(dados)}`).catch(() => null);
  return resposta?.ok && !resposta.redirected ? resposta.json() : null;
};

// Campo de texto com lista de sugestões: setas, Enter, Esc, mouse ou toque.
// opcoes(texto) devolve [{ titulo, detalhe, valor }]; aoEscolher recebe o valor.
const comSugestoes = (campo, { opcoes, aoEscolher, vazio, espera = 0 }) => {
  const lista = document.createElement("ul");
  lista.className = "sugestoes";
  lista.id = `${campo.id}-sugestoes`;
  lista.setAttribute("role", "listbox");
  lista.setAttribute("aria-label", campo.labels[0].textContent);
  lista.hidden = true;
  campo.after(lista);
  for (const [nome, valor] of Object.entries({ role: "combobox", "aria-autocomplete": "list", "aria-expanded": "false", "aria-controls": lista.id }))
    campo.setAttribute(nome, valor);

  let itens = [], ativo = -1, pedido = 0, relogio;

  const marcar = (indice) => {
    ativo = indice;
    [...lista.children].forEach((li, i) => li.setAttribute("aria-selected", i === ativo));
    if (ativo < 0) return campo.removeAttribute("aria-activedescendant");
    campo.setAttribute("aria-activedescendant", lista.children[ativo].id);
    lista.children[ativo].scrollIntoView({ block: "nearest" });
  };
  const fechar = () => {
    pedido++;
    clearTimeout(relogio);
    lista.hidden = true;
    campo.setAttribute("aria-expanded", "false");
    marcar(-1);
  };
  const escolher = (indice) => {
    const item = itens[indice];
    fechar();
    aoEscolher(item.valor);
  };
  const abrir = async (texto) => {
    const numero = ++pedido;
    const achados = await opcoes(texto);
    if (numero !== pedido || document.activeElement !== campo) return;
    itens = achados ?? [];
    lista.replaceChildren(...itens.map((item, i) => {
      const li = document.createElement("li");
      li.id = `${lista.id}-${i}`;
      li.setAttribute("role", "option");
      const titulo = document.createElement("span");
      titulo.textContent = item.titulo;
      li.append(titulo);
      if (item.detalhe) {
        const detalhe = document.createElement("small");
        detalhe.textContent = item.detalhe;
        li.append(detalhe);
      }
      li.addEventListener("click", () => escolher(i));
      return li;
    }));
    if (!itens.length && vazio && texto.trim().length > 1 && achados) {
      const li = document.createElement("li");
      li.className = "nada";
      li.setAttribute("role", "presentation");
      li.textContent = vazio;
      lista.append(li);
    }
    ativo = -1;
    campo.removeAttribute("aria-activedescendant");
    lista.hidden = !lista.children.length;
    campo.setAttribute("aria-expanded", String(!lista.hidden));
    lista.scrollTop = 0;
  };

  campo.addEventListener("input", () => {
    clearTimeout(relogio);
    relogio = setTimeout(() => abrir(campo.value), espera);
  });
  // Ao clicar em um campo já preenchido, mostra tudo, para ser fácil trocar.
  campo.addEventListener("click", () => { if (lista.hidden) abrir(""); });
  campo.addEventListener("blur", fechar);
  lista.addEventListener("pointerdown", (evento) => evento.preventDefault());
  lista.addEventListener("mousedown", (evento) => evento.preventDefault());
  campo.addEventListener("keydown", (evento) => {
    if (evento.key === "Escape" && !lista.hidden) {
      evento.preventDefault();
      fechar();
    } else if (evento.key === "ArrowDown" || evento.key === "ArrowUp") {
      evento.preventDefault();
      if (lista.hidden) return abrir("");
      if (!itens.length) return;
      const passo = evento.key === "ArrowDown" ? 1 : -1;
      marcar(ativo < 0 ? (passo > 0 ? 0 : itens.length - 1) : (ativo + passo + itens.length) % itens.length);
    } else if (evento.key === "Enter" && !lista.hidden && ativo >= 0) {
      evento.preventDefault();
      escolher(ativo);
    }
  });
};

// Os que começam com o texto vêm antes dos que só o contêm.
const filtrar = (lista, texto, nome) => {
  const procurado = chave(texto);
  if (!procurado) return lista;
  const posicao = (item) => chave(nome(item)).indexOf(procurado);
  return lista.filter((i) => posicao(i) >= 0).sort((a, b) => (posicao(a) > 0) - (posicao(b) > 0));
};

const busca = document.querySelector("#procurar-carro");
const campos = busca.form.elements;
const tipo = document.querySelector("#tipo-motor");
const digite = "Não está na lista. Pode digitar do seu jeito.";
let carros = [], versoes = [], motores = [], numeroDoPedido = 0;
const preenchido = {};

busca.closest("[hidden]").hidden = false;
// Enter na busca não envia o formulário pela metade.
busca.addEventListener("keydown", (evento) => { if (evento.key === "Enter") evento.preventDefault(); });

const daMarca = () => carros.filter((c) => chave(c.marca) === chave(campos.Marca.value));
const motorAtual = () => motores.find((m) => chave(m.nome) === chave(campos.Motor.value));
const temVersao = () => versoes.some((v) => chave(v) === chave(campos.Versao.value));

// Só troca o que está vazio ou o que foi preenchido aqui, nunca o que a pessoa digitou.
const preencher = (nome, valor) => {
  if (campos[nome].value && campos[nome].value !== preenchido[nome]) return;
  campos[nome].value = preenchido[nome] = valor ?? "";
};
const mostrarTipo = () => { tipo.textContent = motorAtual()?.tipo ?? ""; };
const aoMudarMotor = () => {
  mostrarTipo();
  preencher("CodigoMotor", motorAtual()?.codigo);
  preencher("Combustivel", motorAtual()?.combustivel);
};

// Busca versões e motores do modelo. Os do modelo anterior não valem para o novo, então saem.
const carregar = async (trocou) => {
  const numero = ++numeroDoPedido;
  const dados = await buscarJson("/veiculos/opcoes", { marca: campos.Marca.value, modelo: campos.Modelo.value });
  if (!dados || numero !== numeroDoPedido) return;
  const tinhaMotor = motorAtual(), tinhaVersao = temVersao();
  ({ motores, versoes } = dados);
  if (!trocou) return mostrarTipo();
  if (tinhaVersao && !temVersao()) campos.Versao.value = "";
  if (tinhaMotor && !motorAtual()) campos.Motor.value = "";
  aoMudarMotor();
};

const aoMudarMarca = () => {
  const doModelo = (c) => chave(c.modelo) === chave(campos.Modelo.value);
  if (carros.some(doModelo) && daMarca().length && !daMarca().some(doModelo)) campos.Modelo.value = "";
  carregar(true);
};

comSugestoes(busca, {
  espera: 180,
  vazio: "Nenhum carro encontrado. Preencha os campos abaixo do seu jeito.",
  opcoes: async (texto) => texto.trim().length < 2 ? [] : (await buscarJson("/veiculos/procurar", { texto }))?.map((c) => ({
    titulo: `${c.marca} ${c.modelo}${c.motor ? ` ${c.motor}` : ""}`,
    detalhe: c.motor ? juntar(c.codigo, c.tipo, c.combustivel) : "Escolher o motor depois",
    valor: c,
  })),
  aoEscolher: async (c) => {
    campos.Marca.value = c.marca;
    campos.Modelo.value = c.modelo;
    if (c.motor) {
      // A escolha é explícita: vale por cima do motor que estava antes.
      campos.Motor.value = c.motor;
      campos.CodigoMotor.value = preenchido.CodigoMotor = c.codigo ?? "";
      if (c.combustivel) campos.Combustivel.value = preenchido.Combustivel = c.combustivel;
    }
    busca.value = "";
    campos[c.motor ? "Versao" : "Motor"].focus();
    await carregar(true);
  },
});
comSugestoes(campos.Marca, {
  vazio: digite,
  opcoes: (texto) => filtrar([...new Set(carros.map((c) => c.marca))], texto, (m) => m).map((m) => ({ titulo: m, valor: m })),
  aoEscolher: (marca) => { campos.Marca.value = marca; aoMudarMarca(); },
});
comSugestoes(campos.Modelo, {
  vazio: digite,
  opcoes: (texto) => {
    const lista = daMarca().length ? daMarca() : carros;
    return filtrar(lista, texto, (c) => c.modelo).map((c) => ({ titulo: c.modelo, detalhe: lista === carros ? c.marca : "", valor: c }));
  },
  aoEscolher: (c) => { campos.Marca.value = c.marca; campos.Modelo.value = c.modelo; carregar(true); },
});
comSugestoes(campos.Versao, {
  opcoes: (texto) => filtrar(versoes, texto, (v) => v).map((v) => ({ titulo: v, valor: v })),
  aoEscolher: (versao) => { campos.Versao.value = versao; },
});
comSugestoes(campos.Motor, {
  opcoes: (texto) => filtrar(motores, texto, (m) => `${m.nome} ${m.codigo ?? ""}`).map((m) => ({ titulo: m.nome, detalhe: juntar(m.codigo, m.tipo), valor: m })),
  aoEscolher: (m) => { campos.Motor.value = m.nome; aoMudarMotor(); },
});

campos.Marca.addEventListener("change", aoMudarMarca);
campos.Modelo.addEventListener("change", () => carregar(true));
campos.Motor.addEventListener("input", aoMudarMotor);
buscarJson("/veiculos/modelos", {}).then((lista) => { carros = lista ?? []; });
carregar(false);
