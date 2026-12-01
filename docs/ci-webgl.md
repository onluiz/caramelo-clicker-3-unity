# Build WebGL no GitHub Actions

O workflow `.github/workflows/webgl.yml` gera o build WebGL na nuvem com o [GameCI](https://game.ci) (imagem `unityci/editor` do Unity 6000.3.27f1, a versão vem de `ProjectSettings/ProjectVersion.txt`).

## Quando roda

- **Pull requests e pushes no `main`** que mexem em `Assets/`, `Packages/` ou `ProjectSettings/`: gera o build para conferir que o WebGL continua compilando e publica o resultado como artefato `WebGL` (fica 14 dias na página da execução, em *Actions*).
- **Manual** (*Actions > WebGL build > Run workflow*): o mesmo, e com a opção **commit_build** marcada, rodando no `main`, o build novo substitui `Build/WebGL` num commit no `main`. O Vercel faz o deploy desse commit como já faz hoje.

Nada é commitado sem marcar essa opção. O repositório é público, então os minutos do GitHub Actions são gratuitos. Um build sem cache leva por volta de 15 a 30 minutos; com o cache da pasta `Library` fica mais rápido.

## Secrets necessários

Em *Settings > Secrets and variables > Actions > New repository secret* no GitHub, crie três secrets:

| Secret | Conteúdo |
| --- | --- |
| `UNITY_LICENSE` | o conteúdo inteiro do arquivo de licença `Unity_lic.ulf` |
| `UNITY_EMAIL` | o e-mail da sua conta Unity |
| `UNITY_PASSWORD` | a senha da sua conta Unity |

### Como pegar o arquivo de licença (Personal)

A Unity não ativa mais licença Personal manualmente pelo site, então o arquivo vem do Unity Hub:

1. Abra o Unity Hub logado na sua conta e confira em *Preferences > Licenses* que a licença Personal está ativa.
2. Abra `C:\ProgramData\Unity\Unity_lic.ulf` no Bloco de Notas (a pasta `ProgramData` é oculta; cole o caminho na barra do Explorer).
3. Copie todo o conteúdo, do `<?xml` até o fim, e cole no secret `UNITY_LICENSE`.

Observações:

- A conta precisa ter senha. Se você entra na Unity só com Google ou Apple, defina uma senha em id.unity.com antes.
- Se a ativação falhar no futuro (licença renovada ou expirada), abra o Unity Hub de novo e recopie o `.ulf`.
- Nunca commite o `.ulf` nem coloque a senha em arquivos do repositório.

## O que o build não inclui

Nada de Android entra no WebGL: o `FIREBASE_ANALYTICS` só é definido para Android (`Assets/Editor/FirebaseSetup.cs`), e o SDK do Firebase e o `google-services.json` não estão no repositório, então o build na nuvem não depende deles.
