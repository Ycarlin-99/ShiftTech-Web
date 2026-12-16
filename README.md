# Shift Tech

Sistema web de gestão para oficina mecânica: do carro que chega ao pátio até a entrega, com orçamento, estoque de peças e acompanhamento pelo cliente.

![Pátio: cada veículo aparece na etapa em que está](docs/telas/patio.png)

## O que faz

- **Pátio**: os veículos na oficina, separados por etapa, com os atrasados em destaque.
- **Ordem de serviço**: diagnóstico, peças, serviços, mão de obra, total, histórico de quem mudou o quê e versão para imprimir.
- **Estoque ligado à OS**: adicionar uma peça dá baixa; remover o item ou cancelar a OS devolve.
- **Compras de peças**: o que falta comprar, o que já foi comprado e o que está disponível. Ao receber, a peça entra no estoque.
- **Link para o cliente**: acompanha o serviço pelo celular, sem login e sem expor dados pessoais.
- **Financeiro**: faturamento, total de gastos e lucro por mês e por OS, com lançamento de despesas.
- **Acesso por pessoa**: três perfis e, em cada conta, o que ela pode ver de dinheiro.

| Ordem de serviço | O que o cliente vê |
|---|---|
| ![Ordem de serviço com itens, total e histórico](docs/telas/ordem.png) | ![Acompanhamento no celular](docs/telas/celular-acompanhar.png) |

![Financeiro: faturamento, gastos e lucro do mês](docs/telas/financeiro.png)

![Compras: peças no estoque mínimo e pedidos da equipe](docs/telas/compras.png)

## Quem vê o quê

| | Mecânico | Atendente | Administrador |
|---|---|---|---|
| Atualizar OS e usar peças | Sim | Sim | Sim |
| Consultar o estoque e pedir peças | Sim | Sim | Sim |
| Comprar e receber peças | Não | Sim | Sim |
| Clientes, abertura e entrega | Não | Sim | Sim |
| Ver valores: preços e totais | Liberável | Padrão | Sempre |
| Alterar preços e cadastrar peças | Liberável | Liberável | Sempre |
| Ver financeiro: custos, despesas e lucro | Liberável | Liberável | Sempre |
| Contas de usuário | Não | Não | Sim |

O administrador libera cada item em **Usuários**, pessoa por pessoa. A permissão é conferida no servidor: quem não pode ver um valor não o recebe, e o que enviar à mão é ignorado.

## Como rodar

Você precisa do [SDK do .NET 10](https://dotnet.microsoft.com/download) ou mais novo e do SQL Server LocalDB, que vem com o Visual Studio.

```
dotnet run --project src/ShiftTech.Web
```

Abra http://localhost:5080. O banco é criado sozinho, com dados fictícios, e a tela de entrada tem um botão para cada perfil.

Para usar outro SQL Server, troque a conexão `ShiftTech` em `appsettings.json`.

Para colocar na internet, siga [docs/publicar.md](docs/publicar.md).

### Testes

```
dotnet test
```

São testes das regras da oficina e do sistema inteiro, este contra um SQL Server real, em um banco temporário que é apagado no fim.

## Tecnologias

C#, ASP.NET Core MVC, Entity Framework Core, SQL Server, xUnit. HTML e CSS próprios, sem framework.

## Organização

| Pasta | Conteúdo |
|---|---|
| `src/ShiftTech.Core` | As regras da oficina. Não conhece tela nem banco. |
| `src/ShiftTech.Web` | Controllers, views, banco (`Dados`) e segurança (`Infra`). |
| `tests/ShiftTech.Tests` | Testes das regras e do sistema. |

Para entender o código, siga uma ação do começo ao fim: o botão **Adicionar peça** em `Views/Ordens/Detalhes.cshtml`, depois `OrdensController.AdicionarPeca`, `OrdemServico.AdicionarPeca` e `Peca.Retirar`.

## Decisões

- **As regras ficam na classe `OrdemServico`.** Itens e status só mudam pelos métodos dela, então nenhuma tela consegue pular uma regra.
- **Sem cadastro em dobro.** O igual é recusado, mesmo com maiúscula, acento, plural ou ordem diferente ("filtro oleo" e "Filtro de óleo"). O parecido (nome, telefone, placa com um número trocado) mostra o que já existe e só entra depois de a pessoa confirmar.
- **Motor e versão seguem o modelo.** A busca do cadastro entende "golf ea888", "hr v" e pequenos erros, e preenche o carro inteiro. A lista é uma referência: o administrador corrige pela tela, e o que falta pode ser digitado.
- **Um carro tem um só cadastro.** A placa antiga e a Mercosul do mesmo carro (ABC1234 e ABC1C34) contam como iguais, e quem garante é o banco.
- **O cliente da OS vem do veículo.** Não há como abrir uma OS com o cliente de um e o carro de outro.
- **Preço e custo são copiados para a OS.** Reajustar o catálogo não muda um orçamento nem um lucro já apurado.
- **A peça vira gasto quando é usada, não quando é comprada.** Estoque parado não aparece como prejuízo.
- **A lista de compras se monta sozinha.** Entra a peça que está no mínimo, descontando o que já está a caminho, para ninguém comprar duas vezes.
- **O mecânico lança o serviço sem valor.** O atendimento define o preço, e o veículo não é entregue enquanto faltar.
- **Duas pessoas não gastam a mesma última peça.** O banco detecta a alteração simultânea (`rowversion`) e a segunda recebe um aviso.
- **Uma OS é cancelada, nunca apagada.** O histórico continua lá.
- **CNPJ com letras é aceito**, no formato alfanumérico.

## Segurança

Senhas com hash, bloqueio por 15 minutos após 5 erros, login obrigatório em todas as páginas por padrão, proteção contra CSRF e sessões encerradas ao trocar a senha ou o perfil.

Fora da demonstração, deixe `Demonstracao` como `false` e defina o primeiro administrador por variáveis de ambiente: `Admin__Email` e `Admin__Senha`.

Se duas pessoas editam a mesma ordem de serviço, quem salva depois é avisado e vê os dois textos, sem que um apague o outro. Toda remoção de item fica no histórico interno, com o nome de quem removeu.

Na demonstração pública, os dados são restaurados todo dia, as contas abertas a visitantes não podem ser mudadas e há limite de pedidos por minuto. A restauração se recusa a apagar um banco que não seja de demonstração.

## Origem

Nasceu como projeto em equipe na disciplina de Programação Orientada a Objetos da Unifafibe, em Windows Forms ([repositório original](https://github.com/soNoo26/ProjetoPOO)). O tema, o nome e o logo vêm de lá. Esta versão foi reescrita para a web.

| | Windows Forms | Esta versão |
|---|---|---|
| Acesso | Sem login, senha em texto no banco | Login com perfis e senha com hash |
| Painel | Números fixos | Dados reais |
| Peças | Digitadas à mão na OS | Estoque com entradas e saídas |
| Status | Qualquer um para qualquer um | Etapas com regras |
| Testes | Nenhum | Automatizados |
