# Como colocar no ar (Azure)

O sistema usa duas peças do Azure: o **App Service**, que roda o site, e o **SQL Database**, que guarda os dados. As duas têm opção gratuita.

Os nomes das telas do Azure mudam às vezes. Se algo estiver diferente, procure a opção mais parecida.

## 1. Conta

Crie a conta em [Azure for Students](https://azure.microsoft.com/free/students/), com o e-mail da faculdade. Ela não pede cartão de crédito e é para maiores de 18 anos, matriculados em tempo integral no ensino superior. Quem aprova é a Microsoft.

A oferta **Starter** não serve: ela não dá direito ao banco gratuito.

## 2. Banco de dados

No portal, procure **SQL databases** e clique em **Create**.

1. Aplique a oferta gratuita, no aviso **Apply offer**. Confira que o custo estimado é zero.
2. Em **Resource group**, crie `shifttech`.
3. Em **Database name**, use `ShiftTechWeb`.
4. Em **Server**, crie um novo. Escolha **SQL authentication** e anote o usuário e a senha.
5. Quando o limite gratuito acabar, escolha **Auto-pause the database until next month**. Assim ele para em vez de cobrar.
6. Na aba **Networking**, escolha **Public endpoint** e marque **Allow Azure services and resources to access this server**.

## 3. Site

Procure **App Services**, clique em **Create** e depois em **Web App**.

| Campo | Valor |
|---|---|
| Resource group | `shifttech` |
| Name | o endereço do site, como `shifttech-oficina` |
| Publish | Code |
| Runtime stack | .NET 10 |
| Operating System | Linux |
| Region | a mesma do banco, se puder |
| Pricing plan | **Free F1** |

Na aba **Deployment**, ative **Basic authentication**. O envio pelo GitHub precisa dela.

## 4. Configurações do site

No Web App, abra **Settings > Environment variables** e adicione em **App settings**:

| Nome | Valor |
|---|---|
| `DemonstracaoPublica` | `true` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` |
| `ConnectionStrings__ShiftTech` | a conexão abaixo |

```
Server=tcp:SEU-SERVIDOR.database.windows.net,1433;Database=ShiftTechWeb;User ID=USUARIO;Password=SENHA;Encrypt=True;Connect Timeout=60
```

Clique em **Apply**. A senha fica só aqui: nunca a coloque no código nem no GitHub.

## 5. Envio automático pelo GitHub

1. No Web App, em **Overview**, clique em **Download publish profile**.
2. No repositório do GitHub, abra **Settings > Secrets and variables > Actions**.
3. Em **Secrets**, crie `AZURE_PERFIL` e cole todo o conteúdo do arquivo baixado. Depois, apague o arquivo do computador.
4. Em **Variables**, crie `AZURE_APP` com o nome do Web App.
5. Na aba **Actions**, abra **Testes**, clique em **Run workflow** e confirme.

A partir daí, todo envio para a `main` que passar nos testes vai para o ar sozinho.

## O que esperar

- **Primeira visita demora.** Sem visitas, o site e o banco dormem. Acordar pode levar mais de um minuto.
- **Os dados voltam ao início** toda vez que o site liga e todo dia às 4h.
- **As três contas dos botões não mudam**, para um visitante não trancar os outros.
- **O plano gratuito tem limites** de uso por dia. Se passar, o site para até o dia seguinte.

## Se não abrir

No Web App, veja **Log stream**.

| Mensagem | O que conferir |
|---|---|
| Não foi possível abrir o banco no Azure | Nome do banco, senha e o acesso dos serviços do Azure (passo 2) |
| Este banco não é de demonstração | O banco tem dados de outro uso. Nada foi apagado; use um banco vazio |

## Para uma oficina de verdade

Não use `DemonstracaoPublica`, porque ela apaga os dados todo dia. Use um banco separado e defina `Admin__Email` e `Admin__Senha` antes da primeira execução.
