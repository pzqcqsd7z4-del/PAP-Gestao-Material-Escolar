# SRGMEE — Plano de testes da Etapa 10

Testes feitos **por pessoas, no PC da escola**, depois de instalar a aplicação com o instalador.
O teste automático no GitHub (`.github/workflows/windows.yml`) já confirma que as janelas abrem e que o ciclo principal funciona. Estes testes verificam o que uma máquina não verifica:
- o leitor USB verdadeiro;
- o aspeto das janelas;
- se é fácil de usar;
- casos de erro do dia a dia.

Como usar este plano:
1. Imprimir este plano e a página [`etiquetas-codigos-barras.html`](etiquetas-codigos-barras.html) (abrir no navegador → Imprimir, a 100%).
2. Em cada teste, marcar **OK** ou **Falhou**. Se falhou, preencher uma ficha de erro (fim do documento).
3. No fim, guardar as folhas preenchidas: servem de prova na apresentação da PAP.

---

## 0. Preparação (feita pelo aluno, antes de chamar os testadores)

| # | Passo | Feito |
|---|---|---|
| 0.1 | MySQL Server 8.0 instalado no PC (ou num servidor da escola acessível). | ☐ |
| 0.2 | Scripts `01` a `05` corridos (ver `database/README.md`), com uma palavra-passe escolhida para `srgmee_app` no script 04. | ☐ |
| 0.3 | Instalador gerado (`.\instalador\publicar.ps1`) ou descarregado do GitHub (Actions → Artifacts → SRGMEE-instalador). | ☐ |
| 0.4 | Leitor de códigos de barras USB ligado. Teste no Bloco de Notas: ao ler uma etiqueta aparece o número e o cursor muda de linha (Enter). | ☐ |
| 0.5 | Etiquetas impressas. | ☐ |
| 0.6 | Testadores: pelo menos **1 professor** e **1 pessoa no papel de administrador** (ex.: funcionário ou outro professor). | ☐ |

Contas dos dados de exemplo (palavra-passe `Demo#2026`): `professor@escola.pt` e `admin@escola.pt`.

---

## A. Instalação

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| A1 | Correr `SRGMEE-Setup-1.0.0.exe`. | Pede permissão de administrador; o assistente aparece em português. | | |
| A2 | Na página «Ligação à base de dados», apagar o servidor e carregar em Seguinte. | Aviso: preencher servidor, porta, base de dados e utilizador. Não avança. | | |
| A3 | Escrever a porta `abc`. | Aviso sobre a porta. Não avança. | | |
| A4 | Preencher os dados certos (palavra-passe do script 04) e terminar, deixando «Abrir SRGMEE» marcado. | A aplicação abre no ecrã de entrada. Há atalho no menu Iniciar (e no ambiente de trabalho, se escolhido). | | |
| A5 | Menu Iniciar → «SRGMEE - configurar ligação à base de dados». | Abre o Bloco de Notas com a ligação. | | |

## B. Entrada e segurança

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| B1 | Entrar com `professor@escola.pt` e palavra-passe errada. | Mensagem de erro; não entra. A mensagem não diz se foi o email ou a palavra-passe que falhou. | | |
| B2 | Entrar como professor com a palavra-passe certa, carregando em **Enter**. | Entra na área do professor («Olá, Mariana»). Não aparece nenhum menu de administrador. | | |
| B3 | Terminar sessão e entrar como `admin@escola.pt`. | Entra na área do administrador. | | |
| B4 | Desligar o MySQL (Serviços do Windows → MySQL80 → Parar) e tentar entrar. | Mensagem clara a dizer que a base de dados não está disponível. A aplicação não fecha. Voltar a ligar o MySQL depois. | | |

## C. Professor — consultar e pedir

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| C1 | Visão geral. | Números coerentes com os dados (pedidos ativos, material disponível). | | |
| C2 | Material disponível → pesquisar `tablet`, depois `2000000000459`. | Aparece só o equipamento certo em cada pesquisa. | | |
| C3 | No catálogo, «Adicionar ao carrinho» num equipamento. | Abre a Nova requisição com esse equipamento no carrinho. | | |
| C4 | Tentar enviar o pedido sem finalidade. | Aviso; o pedido não é enviado. | | |
| C5 | Escolher data de devolução **anterior** à data de recolha e enviar. | Aviso; o pedido não é enviado. | | |
| C6 | Preencher local e finalidade e enviar. | Mensagem «Pedido REQ-… enviado para aprovação». O pedido aparece em «As minhas requisições» como Pendente. | | |

## D. Leitor de códigos de barras USB (com as etiquetas impressas)

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| D1 | Abrir Nova requisição sem clicar em nada. | O campo do leitor está selecionado e mostra «● Leitor pronto». | | |
| D2 | Ler a etiqueta do **Tablet**. | Som de confirmação; «Tablet … adicionado ao carrinho»; aparece no carrinho com quantidade 1. | | |
| D3 | Ler a mesma etiqueta mais 2 vezes, depressa. | Quantidade 3 (nenhuma leitura perdida). | | |
| D4 | Ler a etiqueta **TESTE**. | Som de erro e aviso «Nenhum equipamento tem o código 9999999999994». O carrinho não muda. | | |
| D5 | Ler o **Projetor** até passar do disponível (6). | Para no máximo disponível, com aviso. Nunca passa o stock. | | |
| D6 | Clicar no campo «Local», depois ler uma etiqueta. | O código **não** deve ir parar ao campo Local. Anotar o que acontece; se for parar ao Local, é um erro a corrigir. | | |
| D7 | Usar − / + e ✕ no carrinho. | A quantidade e o total atualizam; ✕ remove a linha. | | |
| D8 | Enviar o pedido com 2 equipamentos diferentes. | O pedido mostra os dois, com as quantidades certas. | | |

## E. Administrador — ciclo da requisição

Usar o pedido criado em C6 ou D8.

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| E1 | Visão geral. | O pedido novo conta em «por analisar». | | |
| E2 | Requisições → «Iniciar análise» e depois «Aprovar». | O estado passa a Em análise e depois a Aprovada. Em Equipamentos, a quantidade **reservada** aumenta e a **disponível** diminui. | | |
| E3 | «Em preparação» → «Pronto para levantamento». | Os estados mudam. O professor vê o estado novo nas suas requisições. | | |
| E4 | «Entregar» → confirmar. | Estado Em utilização. Em Equipamentos, as unidades passam de reservadas para em uso. | | |
| E5 | «Registar devolução» com uma observação. | Estado Devolvida. As unidades voltam a ficar disponíveis. O professor vê o pedido no Histórico. | | |
| E6 | Criar outro pedido como professor; como admin, «Recusar» sem motivo. | Não deixa recusar sem motivo. | | |
| E7 | Recusar com motivo «Material em manutenção». | O professor vê o pedido no Histórico com o motivo. As unidades reservadas são libertadas. | | |
| E8 | Movimentos de stock. | Aparecem as reservas, entregas, devoluções e libertações dos testes, com data e responsável. | | |

## F. Administrador — equipamentos e stock

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| F1 | Novo equipamento com código de barras de uma etiqueta que **já existe**. | Aviso de código de barras repetido; não grava. | | |
| F2 | Novo equipamento com dados válidos e quantidade inicial 3. | Aparece na lista e no catálogo do professor com 3 disponíveis. | | |
| F3 | «+ Entrada» de 2 unidades. | Existente passa a 5; aparece em Movimentos. | | |
| F4 | «− Abate» de mais unidades do que as disponíveis. | Recusado, com mensagem. | | |
| F5 | Desativar um equipamento com unidades em uso. | Recusado, com mensagem. | | |
| F6 | Desativar o equipamento novo. | Desaparece do catálogo do professor. | | |

## G. Administrador — utilizadores

| ID | Passos | Resultado esperado | OK / Falhou | Notas |
|---|---|---|---|---|
| G1 | Criar professor com email inválido (`teste@`). | Aviso; não cria. | | |
| G2 | Criar professor com palavra-passe de 5 caracteres. | Aviso (mínimo 8); não cria. | | |
| G3 | Criar professor válido e entrar com ele. | Entra na área do professor. | | |
| G4 | Desativar essa conta e tentar entrar com ela. | Não entra. | | |
| G5 | Tentar desativar a própria conta de administrador. | Recusado. | | |
| G6 | Redefinir a palavra-passe de um professor. | Entra com a nova; a antiga deixa de funcionar. | | |

## H. Aspeto e facilidade de uso (comparar com o design do Figma)

| ID | Verificar | OK / Falhou | Notas |
|---|---|---|---|
| H1 | Cores verde e branco, letras legíveis, nada cortado nem sobreposto. | | |
| H2 | Janela maximizada e janela pequena (ex.: 1366×768): tudo continua utilizável. | | |
| H3 | Acentos corretos em todo o lado (ç, ã, é…). | | |
| H4 | As mensagens de erro explicam o que fazer, sem termos técnicos. | | |

---

## Questionário rápido para cada testador

Responder de 1 (discordo totalmente) a 5 (concordo totalmente).

| Pergunta | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| Foi fácil fazer um pedido de material. | | | | | |
| O leitor de códigos de barras tornou o pedido mais rápido. | | | | | |
| Percebi sempre em que estado estava o meu pedido. | | | | | |
| (Admin) Foi fácil aprovar, entregar e registar devoluções. | | | | | |
| As mensagens de erro foram claras. | | | | | |
| Usaria esta aplicação na escola. | | | | | |

Papel: ☐ Professor ☐ Administrador  Data: ____/____/______

O que mudaria? ____________________________________________

---

## Ficha de erro (uma por problema)

| Campo | Preencher |
|---|---|
| ID do teste (ex.: D6) | |
| O que fiz (passos) | |
| O que esperava | |
| O que aconteceu | |
| Mensagem que apareceu (copiar ou fotografar) | |
| Gravidade | ☐ Impede de usar ☐ Incómodo ☐ Aspeto |
| Data / testador | |

Depois de corrigido, repetir o teste e escrever «Corrigido em …» na ficha.
