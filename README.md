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

Prepare um banco PostgreSQL exclusivo e um servidor SMTP de desenvolvimento. Configure as variáveis no ambiente do processo. As credenciais ficam fora do Git. Os exemplos abaixo usam um coletor SMTP local sem TLS.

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

Abra https://localhost:7143, crie uma conta e cole o código recebido por e-mail. A senha exige pelo menos 10 caracteres com maiúscula, minúscula, número e símbolo. Em Minha conta, configure o 2FA pela chave manual do aplicativo autenticador e guarde os códigos de recuperação.

## Ao reutilizar

- O cadastro é público e exige confirmação de e-mail. Para acesso restrito, proteja também o endpoint de cadastro antes de publicar.
- Altere os nomes dos cookies em WebApi/Configurations/AuthenticationConfig.cs se outras instâncias compartilharem o domínio. Use HTTPS e mantenha as chaves de Data Protection protegidas e persistentes.
- Para outros clientes, consulte GET /api/authentication/csrf e envie o token no header X-CSRF-TOKEN e os cookies em cada POST. Renove o token após mudança de identidade. GET /api/authentication/me retorna a sessão.
- O login recebe e-mail e senha. Se Is2FactorRequired for verdadeiro, repita o login com TwoFactorCode ou TwoFactorRecoveryCode. O logout encerra a sessão local. Troca e redefinição de senha invalidam as demais sessões.
- Antes de expor a API, revise limites de requisições por IP e configuração de proxies confiáveis conforme a infraestrutura.
- A licença da fonte Lato está em WebApp/wwwroot/fonts/lato/OFL.txt.
