# SRGMEE — Sistema de Requisição e Gestão de Material Eletrónico Escolar

Aplicação desktop para Windows, desenvolvida em C# com WPF (.NET 8), para apoiar a gestão do inventário e das requisições de material eletrónico escolar.

## Estado atual

Esta é a primeira versão da interface desktop, adaptada dos ecrãs do Figma.

Inclui:
- Ecrã de entrada para professores e administradores.
- Painel principal com indicadores, catálogo resumido e pedidos recentes.
- Catálogo de material com pesquisa.
- Formulário de nova requisição.
- Consulta das requisições e histórico.
- Navegação entre ecrãs e criação de pedidos em modo de demonstração.
- Identidade visual verde e branca baseada no design do Figma.

**Importante:** os dados apresentados são de demonstração. O início de sessão ainda não valida credenciais e as requisições ainda não são gravadas no SQL Server. A integração com a base de dados e as permissões reais será implementada numa fase seguinte.

## Requisitos

- Windows 10 ou Windows 11.
- Visual Studio 2022 com a carga de trabalho **Desenvolvimento para desktop com .NET**.
- .NET 8 SDK.

## Executar

1. Clonar o repositório:
   ```bash
   git clone https://github.com/pzqcqsd7z4-del/PAP-Gestao-Material-Escolar.git
   ```
2. Abrir `SRGMEE.Desktop/SRGMEE.Desktop.csproj` no Visual Studio.
3. Confirmar que o destino é `net8.0-windows`.
4. Executar com **F5**.

Também é possível executar no terminal do Windows:
```powershell
dotnet restore .\SRGMEE.Desktop\SRGMEE.Desktop.csproj
dotnet run --project .\SRGMEE.Desktop\SRGMEE.Desktop.csproj
```

## Estrutura

```text
SRGMEE.Desktop/
  App.xaml
  App.xaml.cs
  MainWindow.xaml
  MainWindow.xaml.cs
  SRGMEE.Desktop.csproj
```

## Próximas etapas

1. Integrar a aplicação com a base de dados Microsoft SQL Server.
2. Implementar autenticação e autorização para professores e administradores.
3. Substituir os dados de demonstração por consultas reais à base de dados.
4. Implementar aprovação/rejeição, entrega, devolução e histórico de movimentos.
5. Validar regras de disponibilidade e impedir conflitos de requisições.

## Tecnologias

- C#
- WPF
- .NET 8
- Microsoft SQL Server (integração planeada)
