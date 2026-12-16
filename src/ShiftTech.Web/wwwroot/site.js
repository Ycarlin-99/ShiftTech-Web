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
}
