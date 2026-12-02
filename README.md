# Caramel Dog Clicker (Unity)

Clicker feito em Unity 6 (6000.3.27f1). Publicado como WebGL e como app Android (`com.cachorrocaramelo.clicker`).

Detalhes de arquitetura e do fluxo de trabalho com o Editor estão em [CLAUDE.md](CLAUDE.md).

## Build WebGL

Na raiz do projeto, com o Editor aberto:

```powershell
unity command build run --project-path "$PWD" -- --target WebGL --outputPath Build/WebGL --confirm true
unity command build status --project-path "$PWD" --format json   # repita até "completed"
```

Para testar localmente:

```powershell
python -m http.server 55553 -d Build/WebGL
```

e abra `http://localhost:55553`. A pasta `Build/` está no `.gitignore`.

O build também pode ser gerado no GitHub Actions, sem o Editor: veja [docs/ci-webgl.md](docs/ci-webgl.md).

## Deploy no Vercel

O Vercel não roda o Unity, então o deploy é feito a partir do build já gerado, pela CLI.

```powershell
ls Build\WebGL\Build          # confira os nomes dos arquivos (.br ou .unityweb)
cd Build\WebGL
copy ..\..\vercel.json .
npx vercel login              # só na primeira vez
npx vercel deploy --prod
```

Na primeira vez, a CLI faz algumas perguntas:

- Set up and deploy: **Y**
- Link to existing project: **N**
- Project name: o que quiser (por exemplo `caramel-dog-clicker`)
- Directory: **`./`**
- Framework: **Other**, sem build command

O link do projeto fica salvo em `Build\WebGL\.vercel`, então para atualizar basta gerar o build de novo e repetir `npx vercel deploy --prod`.

### Sobre o `vercel.json`

Ele define `Content-Encoding`/`Content-Type` para os arquivos Brotli (`.br`) dentro de `/Build/`. O build usa Brotli com Decompression Fallback, então o jogo também roda sem esses headers, só carrega mais devagar. Se os arquivos gerados tiverem outra extensão (como `.unityweb`), ajuste os padrões `source`.

O save usa `PlayerPrefs` (IndexedDB do navegador), então ele não é compartilhado entre domínios (`localhost` e `*.vercel.app`).

## Assinatura do Android (Google Play)

O keystore de upload fica em `Keystore/carameloclicker-upload.jks` (alias `carameloclicker`). A pasta `Keystore/` e os arquivos `*.jks`/`*.keystore` estão no `.gitignore`: **nunca** versione o keystore nem as senhas. Guarde uma cópia do arquivo e das senhas em um local seguro.

As senhas não ficam no projeto. O script `Assets/Editor/AndroidSigning.cs` as lê de variáveis de ambiente ao abrir o projeto e antes de cada build:

| Variável | Conteúdo |
| --- | --- |
| `CARAMELO_KEYSTORE_PASS` | senha do keystore (arquivo `.jks`) |
| `CARAMELO_KEYSTORE_ALIAS_PASS` | senha da chave (alias) |

Para criar as variáveis no Windows, sem precisar de administrador (use aspas simples se a senha tiver símbolos):

```powershell
[Environment]::SetEnvironmentVariable("CARAMELO_KEYSTORE_PASS", 'sua-senha', "User")
[Environment]::SetEnvironmentVariable("CARAMELO_KEYSTORE_ALIAS_PASS", 'sua-senha', "User")
```

Feche e reabra o Unity depois de criar as variáveis. Sem elas, o Unity pede as senhas em *Project Settings > Player > Android > Publishing Settings*.

## Gerando o build para o Google Play

1. Aumente o **Bundle Version Code** em *Edit > Project Settings > Player > Android > Other Settings*. O Play só aceita um número maior que o último enviado. Mantenha o campo **Version** com o mesmo número.
2. Em *Build Profiles > Android*, marque **Build App Bundle (Google Play)** e gere o `.aab` em `Build/Android/` (pasta ignorada pelo Git).
3. Suba o `.aab` no Play Console numa faixa de teste e, depois de validar, promova para produção. Envie também o `.symbols.zip` do mesmo build para ter crashes nativos legíveis.
4. Volte o build target ativo para WebGL.
