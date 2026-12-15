# SRGMEE — Sistema de Requisição e Gestão de Material Eletrónico Escolar

Aplicação desktop para Windows, desenvolvida em C# com WPF (.NET 8) e base de dados MySQL, para apoiar a gestão do inventário e das requisições de material eletrónico escolar.

A documentação completa do projeto (requisitos, permissões, regras de stock e etapas) está no repositório [pap-](https://github.com/pzqcqsd7z4-del/pap-).

## Estado atual

- Início de sessão validado na base de dados (palavras-passe guardadas como hash BCrypt).
- Painel principal com indicadores calculados a partir da base de dados.
- Catálogo de material com pesquisa por nome, código, categoria ou código de barras.
- Nova requisição: escolha do material, quantidade (limitada ao disponível), local, datas de recolha e devolução, finalidade e observações. O pedido é gravado no MySQL.
- As minhas requisições (ativas) e Histórico (devolvidas e recusadas), com estado e datas.
- Identidade visual verde e branca baseada no design do Figma.

Ainda não existe: ecrãs do administrador (aprovar, entregar, devolver, gerir equipamentos e utilizadores), scanner USB e carrinho com vários equipamentos. A base de dados já tem as regras para tudo isto (ver `database/README.md`).

## Requisitos

- Windows 10 ou Windows 11.
- Visual Studio 2022 com a carga de trabalho **Desenvolvimento para desktop com .NET** (ou o .NET 8 SDK, ou mais recente).
- MySQL Server 8.0.16 ou mais recente (por exemplo, instalado com o MySQL Installer, que inclui o MySQL Workbench).

## Preparar e executar

1. **Criar a base de dados.** Correr os scripts da pasta `database/` por ordem (01 a 05). No script `04_utilizador_aplicacao.sql`, trocar `MUDAR_ESTA_PALAVRA_PASSE` por uma palavra-passe à escolha antes de o correr. Instruções em `database/README.md`.

2. **Configurar a ligação.** Na pasta `SRGMEE.Desktop`, copiar `appsettings.example.json` para `appsettings.local.json` e, nesse ficheiro novo, trocar `COLOQUE_AQUI_A_PALAVRA_PASSE` pela palavra-passe escolhida no passo 1.
   ```powershell
   Copy-Item .\SRGMEE.Desktop\appsettings.example.json .\SRGMEE.Desktop\appsettings.local.json
   notepad .\SRGMEE.Desktop\appsettings.local.json
   ```
   O ficheiro `appsettings.local.json` está no `.gitignore`: a palavra-passe nunca vai para o GitHub.

3. **Executar.** Abrir `SRGMEE.sln` no Visual Studio, escolher `SRGMEE.Desktop` como projeto de arranque e carregar em **F5**. Ou, no terminal:
   ```powershell
   dotnet run --project .\SRGMEE.Desktop\SRGMEE.Desktop.csproj
   ```

4. **Entrar** com uma das contas de teste (palavra-passe `Demo#2026`): `professor@escola.pt` ou `admin@escola.pt`.

Se a ligação falhar, o ecrã de entrada mostra o motivo (ficheiro em falta, MySQL desligado, palavra-passe errada, base de dados por criar).

## Estrutura

```text
database/                Scripts MySQL (tabelas, procedimentos, dados de exemplo, utilizador da aplicação) e testes
SRGMEE.Data/             Acesso ao MySQL: login, catálogo, requisições
  Modelos/               Utilizador, Equipamento, Requisição, estados
  Repositorios/          AutenticacaoRepositorio, EquipamentoRepositorio, RequisicaoRepositorio
SRGMEE.Data.Testes/      Testes automáticos contra um MySQL real
SRGMEE.Desktop/          Aplicação WPF (ecrãs e navegação)
  appsettings.example.json   Modelo da configuração da ligação
```

## Testes

Os testes de `SRGMEE.Data.Testes` precisam de uma base de dados MySQL de teste com os scripts 01 a 05 corridos (eles criam requisições novas). Sem a variável `SRGMEE_TEST_CONNECTION` são ignorados.

```powershell
$env:SRGMEE_TEST_CONNECTION = "Server=localhost;Database=srgmee;User ID=srgmee_app;Password=A_SUA_PALAVRA_PASSE"
dotnet test .\SRGMEE.Data.Testes
```

## Próximas etapas

1. ~~Criar a base de dados MySQL~~ (feito: pasta `database/`).
2. ~~Criar a camada de acesso a dados e substituir os dados de demonstração por dados reais~~ (feito: `SRGMEE.Data`).
3. Permissões por perfil: área do administrador separada da área do professor (o login já existe).
4. Leitor de códigos de barras USB (HID, com Enter no fim) e carrinho com vários equipamentos.
5. Ecrãs do administrador: aprovar/recusar, preparar, entregar, devolver, entradas e abates de stock.
6. Gestão de equipamentos e utilizadores; histórico de movimentos de stock.
