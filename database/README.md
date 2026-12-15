# Base de dados MySQL do SRGMEE

Scripts para criar a base de dados `srgmee` em **MySQL 8.0.16 ou superior**.

## Ordem de execução

| Script | O que faz |
|---|---|
| `01_criar_tabelas.sql` | Cria a base de dados e as tabelas. **Apaga a base `srgmee` se já existir.** |
| `02_procedimentos.sql` | Procedimentos com as regras de requisição e de stock. |
| `03_dados_exemplo.sql` | Dados de demonstração (os mesmos que a aplicação mostra hoje). |
| `04_utilizador_aplicacao.sql` | Cria o utilizador MySQL `srgmee_app` com permissões limitadas. Troque a palavra-passe antes de correr. |
| `05_vistas.sql` | Vistas `vw_catalogo` e `vw_requisicoes` para os ecrãs. |

No **MySQL Workbench**: abra cada ficheiro por ordem (File → Open SQL Script) e carregue no raio ⚡ para executar.

Na linha de comandos (dentro da pasta `database`; o `mysql` tem de estar no PATH). Usa-se `cmd` porque o PowerShell 5.1 estraga os acentos quando envia ficheiros para outros programas:

```powershell
cmd /c "copy /b 01_criar_tabelas.sql+02_procedimentos.sql+03_dados_exemplo.sql+04_utilizador_aplicacao.sql+05_vistas.sql tudo.sql >nul && mysql --default-character-set=utf8mb4 -u root -p < tudo.sql && del tudo.sql"
```

Cada script começa com `SET NAMES utf8mb4` para que os acentos (Portátil, Áudio, mensagens de erro) fiquem corretos.

## Contas de teste

Palavra-passe de ambas: `Demo#2026` (guardada como hash BCrypt).

| Email | Perfil |
|---|---|
| `admin@escola.pt` | ADMINISTRADOR |
| `professor@escola.pt` | PROFESSOR |

## Tabelas

- `utilizadores`: professores e administradores (palavra-passe só em hash BCrypt).
- `categorias`: Portáteis, Tablets, Projetores, Áudio, ...
- `equipamentos`: catálogo, código de barras do scanner e quantidades.
  - `qtd_existente`: total que a escola tem.
  - `qtd_reservada`: requisições aprovadas ainda por entregar.
  - `qtd_em_uso`: entregues e ainda por devolver.
  - `qtd_disponivel`: calculada automaticamente (existente − reservada − em uso). A base de dados não deixa que fique negativa.
- `requisicoes` e `requisicao_itens`: cada requisição (finalidade, local, datas de recolha e devolução) e as linhas do carrinho.
- `requisicao_historico`: cada mudança de estado, quem a fez e quando.
- `movimentos_stock`: cada entrada, abate, reserva, libertação, entrega e devolução.

## Regras (procedimentos)

| Procedimento | Quem | Estado | Stock |
|---|---|---|---|
| `sp_criar_requisicao` | professor ou admin | → PENDENTE | não altera; recusa se já não houver disponível |
| `sp_avancar_estado` | admin | PENDENTE → EM_ANALISE, APROVADA → EM_PREPARACAO, EM_PREPARACAO → DISPONIVEL_LEVANTAMENTO | não altera |
| `sp_aprovar_requisicao` | admin | PENDENTE/EM_ANALISE → APROVADA | disponível → reservada |
| `sp_recusar_requisicao` | admin | até DISPONIVEL_LEVANTAMENTO → RECUSADA | liberta a reserva, se existir |
| `sp_entregar_requisicao` | admin | APROVADA/EM_PREPARACAO/DISPONIVEL_LEVANTAMENTO → ENTREGUE | reservada → em uso |
| `sp_devolver_requisicao` | admin | ENTREGUE → DEVOLVIDA | em uso → disponível |
| `sp_ajustar_stock` | admin | — | ENTRADA ou ABATE de unidades |

`sp_criar_requisicao(professor, finalidade, local, observações, data_recolha, data_devolução, itens, @numero)` recebe o carrinho em JSON, por exemplo
`'[{"equipamento_id": 2, "quantidade": 2}, {"equipamento_id": 3, "quantidade": 1}]'`,
e devolve o número gerado (`REQ-2026-0157`) no último parâmetro.

Cada procedimento corre numa transação e bloqueia as linhas que altera. Se dois administradores aprovarem ao mesmo tempo pedidos que, juntos, ultrapassam o stock, só um é aprovado.

Os erros de regra chegam à aplicação como erro MySQL 1644 (SQLSTATE `45000`) com a mensagem em português, pronta a mostrar ao utilizador.

## Segurança

- A aplicação deve ligar-se como `srgmee_app`, nunca como `root`.
- `srgmee_app` pode ler tudo, mas **não pode alterar quantidades diretamente**: só através dos procedimentos.
- A palavra-passe do MySQL fica num ficheiro de configuração local, fora do GitHub.
- As alterações a equipamentos, categorias e utilizadores feitas pela aplicação começam por chamar `sp_validar_utilizador` para confirmar que quem pede é um administrador ativo.
- Limitação conhecida: quem tiver a palavra-passe de `srgmee_app` consegue, fora da aplicação, editar dados descritivos de equipamentos e contas. As quantidades em stock e as requisições continuam protegidas pelos procedimentos. Para fechar esta porta seria preciso uma API entre a aplicação e o MySQL (ver «Questões em aberto» no README do repositório pap-).

## Testes

Em `testes/`:
- `testar_regras.sql`: percorre o ciclo completo (criar, aprovar, preparar, entregar, devolver) e mostra as quantidades em cada passo.
- `testar_erros.sh`: confirma que os casos proibidos falham com a mensagem certa (precisa de bash, por exemplo Git Bash).

Corra os testes numa base de dados de teste: eles criam requisições novas.
