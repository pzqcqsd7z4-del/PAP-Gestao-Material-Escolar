# SRGMEE — Sistema de Requisição e Gestão de Material Eletrónico Escolar

Aplicação desktop para Windows, desenvolvida em C# com WPF (.NET 8) e base de dados MySQL, para apoiar a gestão do inventário e das requisições de material eletrónico escolar.

A documentação completa do projeto (requisitos, permissões, regras de stock e etapas) está no repositório [pap-](https://github.com/pzqcqsd7z4-del/pap-).

## Estado atual

Cada perfil vê a sua área depois de entrar.

**Área do professor**
- Início de sessão validado na base de dados (palavras-passe guardadas como hash BCrypt).
- Painel principal com indicadores calculados a partir da base de dados.
- Catálogo de material com pesquisa por nome, código, categoria ou código de barras.
- Nova requisição com **leitor de códigos de barras USB** e **carrinho**: cada leitura junta o equipamento ao carrinho (ou aumenta a quantidade), com confirmação visual e sonora. Também se pode escolher da lista ou a partir do catálogo. No carrinho vê-se a imagem, o código de barras, a disponibilidade, e pode-se alterar quantidades (nunca acima do disponível) ou remover. Depois indica-se o local, as datas de recolha e devolução e a finalidade. O pedido é gravado no MySQL.
- As minhas requisições (ativas) e Histórico (devolvidas e recusadas), com estado, datas e motivo de recusa.

**Área do administrador**
- Visão geral: pedidos por analisar, por entregar, em utilização e em atraso; equipamentos esgotados.
- Requisições: filtros por estado e ações conforme o estado (iniciar análise, aprovar, recusar com motivo, em preparação, pronto para levantamento, entregar, registar devolução).
- Equipamentos: criar, editar, ativar/desativar, nova categoria, entradas e abates de stock.
- Utilizadores: criar contas (professor ou administrador), ativar/desativar, redefinir palavra-passe.
- Movimentos de stock: histórico de todas as alterações às quantidades.

Identidade visual verde e branca baseada no design do Figma, nas duas áreas.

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

4. **Entrar** com uma das contas de teste (palavra-passe `Demo#2026`): `professor@escola.pt` (área do professor) ou `admin@escola.pt` (área do administrador).

Se já tinha criado a base de dados numa versão anterior, corra de novo os scripts 01 a 05 (o 01 apaga e recria a base de dados `srgmee`).

Se a ligação falhar, o ecrã de entrada mostra o motivo (ficheiro em falta, MySQL desligado, palavra-passe errada, base de dados por criar).

## Instalador para Windows

Para instalar num PC da escola sem Visual Studio. O instalador já inclui o .NET; só é preciso o MySQL (no mesmo PC ou num servidor da escola).

**Gerar o instalador** (uma vez, num PC com o .NET 8 SDK):
```powershell
winget install JRSoftware.InnoSetup
.\instalador\publicar.ps1
```
O resultado fica em `instalador\saida\SRGMEE-Setup-1.0.0.exe` (cerca de 70 MB).

**Instalar:**
1. Criar a base de dados com os scripts 01 a 05 (ver acima). O instalador também copia os scripts para `C:\Program Files\SRGMEE\database`.
2. Correr `SRGMEE-Setup-1.0.0.exe`. O instalador pede o servidor MySQL, a porta, a base de dados, o utilizador (`srgmee_app`) e a palavra-passe.
3. A ligação fica gravada em `C:\ProgramData\SRGMEE\appsettings.local.json`, partilhada por todos os utilizadores do PC. Para a mudar depois: menu Iniciar → **SRGMEE - configurar ligação à base de dados**.

Se deixar a palavra-passe em branco, o instalador não cria a configuração; a aplicação explica no ecrã de entrada o que falta. Ao reinstalar ou atualizar, a configuração existente é mantida. Ao desinstalar, a configuração fica no disco de propósito; pode apagar a pasta `C:\ProgramData\SRGMEE` à mão.

A aplicação procura `appsettings.local.json` primeiro na pasta dela e depois em `C:\ProgramData\SRGMEE`.

**Teste automático no Windows.** A cada envio para o GitHub, o GitHub Actions (`.github/workflows/windows.yml`) faz o seguinte num Windows:
- compila e gera o instalador;
- instala-o em modo silencioso;
- instala o MySQL e corre todos os testes;
- abre a aplicação e percorre as janelas (`instalador/testes/teste-janelas.ps1`): entrada, catálogo, leitor + carrinho, envio do pedido, aprovação, entrega e devolução pelo administrador, equipamentos, utilizadores, movimentos e, no fim, o pedido «Devolvida» no histórico do professor;
- desinstala.

O instalador gerado e as capturas de ecrã de cada passo ficam em **Actions → execução → Artifacts**.

## Leitor de códigos de barras

Qualquer leitor USB que funcione como teclado (HID) serve, sem instalar nada:

1. Ligue o leitor ao PC. Se ele "escrever" o código num Bloco de Notas, está pronto.
2. Na aplicação, abra **Nova requisição**. O campo «Leitor de códigos de barras» fica selecionado e mostra «● Leitor pronto».
3. Leia o código de barras do equipamento. O leitor deve terminar com **Enter** (a configuração de fábrica da maioria); **Tab** também é aceite.

Os códigos de barras de cada equipamento são definidos pelo administrador em **Equipamentos → Editar**. Nos dados de exemplo:

| Equipamento | Código de barras |
|---|---|
| Portátil Lenovo ThinkPad E14 | `2000000000015` |
| Tablet Samsung Galaxy Tab A9 | `2000000000251` |
| Projetor Epson EB-W06 | `2000000000459` |
| Auscultadores Logitech H390 | `2000000000534` |

Sem leitor, pode testar escrevendo um destes códigos no campo e carregando em Enter.

Para testar com um leitor verdadeiro, imprima [`docs/etiquetas-codigos-barras.html`](docs/etiquetas-codigos-barras.html) (abrir no navegador e imprimir a 100%): tem estes códigos e um código inexistente para testar o aviso.

As imagens dos equipamentos (campo «Imagem») podem ser um caminho no PC (ex.: `C:\SRGMEE\imagens\portatil.jpg`), um caminho relativo à pasta da aplicação, ou um endereço `https://`. Sem imagem, aparece o ícone verde.

## Estrutura

```text
database/                Scripts MySQL (tabelas, procedimentos, dados de exemplo, utilizador da aplicação) e testes
SRGMEE.Data/             Acesso ao MySQL
  Modelos/               Utilizador, Equipamento, Requisição, Movimento, estados, Carrinho
  Repositorios/          Autenticacao, Equipamento, Requisicao, Utilizador
SRGMEE.Data.Testes/      Testes automáticos contra um MySQL real
SRGMEE.Desktop/          Aplicação WPF
  MainWindow.xaml.cs     Login, navegação e área do professor
  MainWindow.Admin.cs    Área do administrador
  MainWindow.Carrinho.cs Leitor de códigos de barras e carrinho
  PromptDialog.cs        Janelas para pedir um texto, número ou confirmação
  appsettings.example.json   Modelo da configuração da ligação
  Recursos/srgmee.ico    Ícone da aplicação
instalador/              publicar.ps1, SRGMEE.iss (Inno Setup) e teste automático das janelas
.github/workflows/       Teste automático no Windows (GitHub Actions)
docs/                    Plano de testes da Etapa 10 e etiquetas de códigos de barras para imprimir
```

## Testes

Os testes do carrinho e do leitor correm sempre. Os testes da base de dados precisam de uma base de dados MySQL de teste com os scripts 01 a 05 corridos (eles criam requisições novas); sem a variável `SRGMEE_TEST_CONNECTION` são ignorados.

```powershell
$env:SRGMEE_TEST_CONNECTION = "Server=localhost;Database=srgmee;User ID=srgmee_app;Password=A_SUA_PALAVRA_PASSE"
dotnet test .\SRGMEE.Data.Testes
```

## Próximas etapas

1. ~~Criar a base de dados MySQL~~ (feito: pasta `database/`).
2. ~~Criar a camada de acesso a dados e substituir os dados de demonstração por dados reais~~ (feito: `SRGMEE.Data`).
3. ~~Permissões por perfil e área do administrador~~ (feito).
4. ~~Leitor de códigos de barras USB e carrinho~~ (feito).
5. ~~Instalador para Windows~~ (feito: pasta `instalador/`).
6. Testes de utilização no Windows com professores e administradores, seguindo [`docs/plano-de-testes-etapa-10.md`](docs/plano-de-testes-etapa-10.md); correção de erros.
