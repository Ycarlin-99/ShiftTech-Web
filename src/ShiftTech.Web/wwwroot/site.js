// O sistema funciona sem JavaScript; aqui ficam só as conveniências.

document.addEventListener("submit", (evento) => {
  const pergunta = evento.submitter?.dataset.confirma ?? evento.target.dataset.confirma;
  if (pergunta && !confirm(pergunta)) evento.preventDefault();
});

document.addEventListener("click", async (evento) => {
  const botao = evento.target.closest("button");
  if (!botao) return;

  if ("imprimir" in botao.dataset) print();

  if (botao.dataset.copiar) {
    const campo = document.querySelector(botao.dataset.copiar);
    try {
      await navigator.clipboard.writeText(campo.value);
      botao.textContent = "Copiado";
    } catch {
      campo.select();
    }
  }

  if (botao.dataset.email) {
    const formulario = botao.closest("form");
    formulario.elements.Email.value = botao.dataset.email;
    formulario.elements.Senha.value = botao.dataset.senha;
  }
});

// Na conta de usuário, cada perfil sugere as permissões dele. O administrador tem todas.
const permissoes = document.querySelector("fieldset[data-permissoes]");
if (permissoes) {
  const perfil = permissoes.closest("form").elements.Perfil;
  const mostrar = () => { permissoes.hidden = perfil.value === "Administrador"; };
  perfil.addEventListener("change", () => {
    const sugeridas = perfil.selectedOptions[0].dataset.permissoes.split(", ");
    for (const caixa of permissoes.querySelectorAll("input")) caixa.checked = sugeridas.includes(caixa.value);
    mostrar();
  });
  mostrar();
}

// No cadastro de veículo, a lista de modelos acompanha a marca escolhida.
const modelos = document.querySelector("#modelos");
if (modelos) {
  const todos = [...modelos.options];
  const marca = document.querySelector("[list=marcas]");
  const filtrar = () => {
    const digitada = marca.value.trim().toLowerCase();
    const daMarca = todos.filter((o) => o.dataset.marca.toLowerCase() === digitada);
    modelos.replaceChildren(...(daMarca.length ? daMarca : todos));
  };
  marca.addEventListener("input", filtrar);
  filtrar();

  // Versões e motores vêm do servidor conforme o modelo. Escolher o motor preenche o código e o combustível.
  const campos = marca.form.elements;
  const dica = document.querySelector("#tipo-motor");
  let motores = [], versoes = [], pedido = 0, preenchido = {};
  const opcao = (valor, texto) => Object.assign(document.createElement("option"), { value: valor, textContent: texto });
  const motorEscolhido = () => motores.find((m) => m.nome.toLowerCase() === campos.Motor.value.trim().toLowerCase());

  const preencher = (campo, valor) => {
    // Só troca o que está vazio ou o que foi preenchido aqui, nunca o que a pessoa digitou.
    if (campos[campo].value && campos[campo].value !== preenchido[campo]) return;
    campos[campo].value = preenchido[campo] = valor ?? "";
  };
  const aoMudarMotor = () => {
    const motor = motorEscolhido();
    dica.textContent = motor?.tipo ?? "";
    preencher("CodigoMotor", motor?.codigo);
    preencher("Combustivel", motor?.combustivel);
  };
  const carregar = async (trocou) => {
    const numero = ++pedido;
    const busca = new URLSearchParams({ marca: marca.value, modelo: campos.Modelo.value });
    const resposta = await fetch(`/veiculos/opcoes?${busca}`).catch(() => null);
    if (!resposta?.ok || resposta.redirected || numero !== pedido) return;
    const eraDaLista = { motor: motorEscolhido(), versao: versoes.includes(campos.Versao.value) };
    ({ motores, versoes } = await resposta.json());
    document.querySelector("#versoes").replaceChildren(...versoes.map((v) => opcao(v, "")));
    document.querySelector("#motores").replaceChildren(...motores.map((m) => opcao(m.nome, [m.codigo, m.tipo].filter(Boolean).join(", "))));
    if (trocou) {
      // O motor e a versão do modelo anterior não valem para o novo.
      if (eraDaLista.versao && !versoes.includes(campos.Versao.value)) campos.Versao.value = "";
      if (eraDaLista.motor && !motorEscolhido()) campos.Motor.value = "";
      aoMudarMotor();
    } else {
      dica.textContent = motorEscolhido()?.tipo ?? "";
    }
  };
  campos.Motor.addEventListener("input", aoMudarMotor);
  marca.addEventListener("change", () => carregar(true));
  campos.Modelo.addEventListener("change", () => carregar(true));
  carregar(false);
}
