# Backoffice — base de dados Supabase

Os conteúdos da visita virtual (temas, POIs, media, visitas guiadas e camadas
construtivas) passam a viver numa base de dados PostgreSQL no Supabase, para
poderem ser editados sem abrir o Unity. O Unity lê tudo de uma só vez através
da função `get_manifesto()`.

## Ficheiros

| Ficheiro | O que faz |
|---|---|
| `supabase/001_schema.sql` | Cria as tabelas, índices e o trigger de `atualizado_em`. |
| `supabase/002_seguranca.sql` | Ativa RLS, define quem lê/escreve e cria o bucket público `media`. |
| `supabase/003_manifesto.sql` | Cria a função `get_manifesto()` (o JSON que o Unity consome). |
| `supabase/004_dados_iniciais.sql` | Insere os 4 temas e os 16 POIs (idempotente). |

Aplicar **sempre por esta ordem**. Todos os ficheiros podem ser corridos de novo
sem dar erro. Atenção: voltar a correr o `004` repõe os textos/posições dos 16
POIs por cima de alterações feitas entretanto no backoffice.

## Aplicar

### Opção A — SQL Editor (no browser)

1. Abrir o projeto em <https://supabase.com/dashboard> → **SQL Editor** → **New query**.
2. Colar o conteúdo de `001_schema.sql` e carregar em **Run**.
3. Repetir para `002`, `003` e `004`, por esta ordem.

### Opção B — linha de comandos (`psql`)

1. No dashboard, botão **Connect** → copiar a *connection string* (URI) e
   guardá-la em `SUPABASE_DB_URL` no `Backoffice/.env` (contém a password da
   base de dados — nunca no Git).
2. Correr os 4 ficheiros por ordem (para ao primeiro erro):

```powershell
foreach ($f in Get-ChildItem Backoffice/supabase/*.sql | Sort-Object Name) { psql $env:SUPABASE_DB_URL -v ON_ERROR_STOP=1 -f $f.FullName }
```

### Opção C — Supabase CLI (migrações)

A CLI aplica ficheiros da pasta `supabase/migrations/` com nomes do tipo
`<timestamp>_nome.sql`. Para a usar, copiar os 4 ficheiros para essa pasta
mantendo a ordem (ex.: `20261128000001_schema.sql`, `..._seguranca.sql`, …) e:

```powershell
npx supabase login
```

```powershell
npx supabase link --project-ref <ref-do-projeto>
```

```powershell
npx supabase db push
```

## Chaves e variáveis de ambiente

As chaves **nunca** ficam escritas em ficheiros do repositório. Guardar num
ficheiro `Backoffice/.env` (já está no `.gitignore`, não vai para o Git):

```
SUPABASE_URL=https://<ref-do-projeto>.supabase.co
SUPABASE_ANON_KEY=<chave anon / publishable>
```

A chave `anon` encontra-se em **Project Settings → API**. A chave
`service_role` dá acesso total e não deve ser usada no Unity nem partilhada.

## Testar

Carregar as variáveis do `.env` na sessão (PowerShell):

```powershell
Get-Content Backoffice/.env | ForEach-Object { if ($_ -match '^\s*([^#=]+)=(.*)$') { Set-Item "env:$($matches[1].Trim())" $matches[2].Trim() } }
```

Pedir o manifesto (bash / Git Bash):

```bash
curl -X POST "$SUPABASE_URL/rest/v1/rpc/get_manifesto" \
  -H "apikey: $SUPABASE_ANON_KEY" \
  -H "Content-Type: application/json"
```

Em PowerShell (`curl.exe`, para não usar o alias do `Invoke-WebRequest`):

```powershell
curl.exe -X POST "$env:SUPABASE_URL/rest/v1/rpc/get_manifesto" -H "apikey: $env:SUPABASE_ANON_KEY" -H "Content-Type: application/json"
```

Resultado esperado: um JSON com `versao_dados`, `ultima_atualizacao`, `temas`
(4), `pois` (só os ativos: P01, P04, P05), `visitas` e `camadas` (vazias por
agora).

Para confirmar que o público não consegue escrever, este pedido deve falhar
(erro de permissão):

```bash
curl -X PATCH "$SUPABASE_URL/rest/v1/poi?id=eq.P01" \
  -H "apikey: $SUPABASE_ANON_KEY" -H "Content-Type: application/json" \
  -d '{"titulo_pt":"teste"}'
```
