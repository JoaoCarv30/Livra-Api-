# Livra

Base .NET 10 com ASP.NET Core Identity, EF Core, PostgreSQL e Blazor WebAssembly. A WebApi também serve o frontend, na mesma origem HTTPS.

## Estrutura

- WebApp apresenta os fluxos de conta e usa os contratos de Infra.CrossCutting.Models.
- WebApi expõe /api/authentication, valida CSRF e limita tentativas por IP.
- Application coordena os fluxos de autenticação usando Identity e Integration.EmailSender.
- Domain define o usuário. Infra.Data contém o DbContext do Identity e Infra.CrossCutting.IoC registra os serviços.
- Tests executa testes de integração HTTP com EF em memória e captura os e-mails sem acessar SMTP.

## Compilar e testar

Com o SDK .NET 10, execute na raiz. Os testes dispensam serviços externos.

```sh
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

## Executar localmente

Prepare um banco PostgreSQL exclusivo. Em Development, o envio de e-mails está temporariamente desativado e o login dispensa confirmação. Para testar o envio e a recuperação de senha, defina `EmailOptions__Enabled=true` e configure o SMTP. Configure as variáveis no ambiente do processo. As credenciais ficam fora do Git. Os exemplos abaixo usam um coletor SMTP local sem TLS.

```sh
export ConnectionStrings__Default='Host=localhost;Database=livra;Username=USUARIO;Password=SENHA'
export EmailOptions__Host=localhost
export EmailOptions__Port=1025
export EmailOptions__From=conta@example.test
export EmailOptions__EnableSsl=false
```

Para SMTP autenticado, use EmailOptions__CredencialUser e EmailOptions__CredencialPassword e habilite TLS. O programa não lê arquivos .env diretamente.

A base vem sem migrations e não modifica o schema automaticamente. Para uma instalação nova, com dotnet-ef 10 e autorização para preparar o banco, confira a conexão e execute uma única vez:

```sh
dotnet ef migrations add InitialIdentity --project Infra.Data --startup-project WebApi
dotnet ef database update --project Infra.Data --startup-project WebApi
```

Use um certificado HTTPS de desenvolvimento confiável e inicie o host.

```sh
dotnet dev-certs https --trust
dotnet run --project WebApi
```

Abra https://localhost:7143, crie uma conta e faça login. Se o envio estiver ativo, confirme o e-mail antes de entrar. A senha exige pelo menos 10 caracteres com maiúscula, minúscula, número e símbolo. Em Minha conta, configure o 2FA pela chave manual do aplicativo autenticador e guarde os códigos de recuperação.

## Ao reutilizar

- O cadastro é público e exige confirmação de e-mail em produção. Para acesso restrito, proteja também o endpoint de cadastro antes de publicar.
- Altere os nomes dos cookies em WebApi/Configurations/AuthenticationConfig.cs se outras instâncias compartilharem o domínio. Use HTTPS e mantenha as chaves de Data Protection protegidas e persistentes.
- Para outros clientes, consulte GET /api/authentication/csrf e envie o token no header X-CSRF-TOKEN e os cookies em cada POST. Renove o token após mudança de identidade. GET /api/authentication/me retorna a sessão.
- O login recebe e-mail e senha. Se Is2FactorRequired for verdadeiro, repita o login com TwoFactorCode ou TwoFactorRecoveryCode. O logout encerra a sessão local. Troca e redefinição de senha invalidam as demais sessões.
- Antes de expor a API, revise limites de requisições por IP e configuração de proxies confiáveis conforme a infraestrutura.
- A licença da fonte Lato está em WebApp/wwwroot/fonts/lato/OFL.txt.

## CRUD da API

As rotas exigem autenticação pelo cookie do Identity. Para POST, PUT e DELETE, obtenha o token em
`GET /api/authentication/csrf` após o login e envie o valor de `token` no cabeçalho `X-CSRF-TOKEN`.
O papel `Admin` é uma função do Identity, independente do tipo de conta. O cadastro público não concede esse papel.

| Recurso em `/api/` | Consulta | Criação, edição e exclusão |
| --- | --- | --- |
| `authors`, `books`, `publishers`, `accountTypes` | Autenticados | Admin |
| `users` | Admin | Admin |
| `userBooks`, `readingSessions` | Proprietário | Proprietário |
| `posts`, `comments` | Autenticados | Autor do registro |

Cada recurso oferece GET e POST na coleção, além de GET, PUT e DELETE em `/api/{recurso}/{id}`.
O GET da coleção aceita `?offset=0&limit=25` com limite máximo de 100 itens. O POST devolve 201 com o
registro e o cabeçalho Location. PUT substitui os campos editáveis e, como DELETE, retorna 204.
Dados inválidos retornam 400, registros ausentes ou fora do escopo retornam 404 e conflitos retornam 409.

Os contratos de entrada e saída ficam em `Application/Crud`. O servidor define a autoria e as datas de criação.
Para adicionar um livro à própria biblioteca, envie um POST para `/api/userBooks` com o ID de um livro cadastrado.

```json
{
  "bookId": "59e38f54-5f07-434e-8fa2-b9e144511f08",
  "readingStatus": 1,
  "currentPage": 12
}
```

Os valores de `readingStatus` são 0 (quero ler), 1 (lendo), 2 (concluído), 3 (pausado) e 4 (abandonado).
Use datas com fuso horário nas sessões de leitura. As notas dos posts são opcionais e vão de 1 a 5.
Em edições, mantenha o livro da biblioteca, o vínculo da sessão e o post e comentário pai de uma resposta.
O cadastro público e os fluxos de senha permanecem em `/api/authentication`. A criação administrativa de
usuários segue a mesma configuração de envio do cadastro público.

## Postman

Importe a [coleção Livra](postman/Livra.postman_collection.json) e inicie a WebApi com o perfil HTTPS.
A variável `baseUrl` aponta para `https://localhost:7143/api`. Configure `email` e `password` localmente
no Postman e execute **Autenticação → Entrar** com uma conta confirmada. Mantenha os cookies habilitados.
A coleção busca o token CSRF antes de cada escrita e salva os IDs retornados pelas criações.

Execute as requisições individualmente em desenvolvimento. A coleção inclui exclusões, alteração de senha e
ativação de segundo fator. Para criar um livro, crie primeiro o autor e a editora ou informe `authorId` e
`publisherId` existentes. Use uma conta com o papel Admin para essas operações de escrita.
