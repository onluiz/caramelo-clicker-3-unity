# Firebase Analytics (só Android)

O código já registra os eventos do jogo (`Assets/Scripts/GameAnalytics.cs`), mas o **SDK do Firebase e o `google-services.json` ainda não estão no projeto**. Sem eles o jogo compila e roda normalmente, e os eventos não vão para lugar nenhum. No Editor cada evento aparece no Console como `[Analytics] nome param=valor`, o que serve para conferir no Play mode. O WebGL nunca recebe Firebase.

## Como funciona

- `GameAnalytics` só chama o Firebase quando o símbolo `FIREBASE_ANALYTICS` está definido para Android.
- `Assets/Editor/FirebaseSetup.cs` liga esse símbolo sozinho (Player Settings > Android > Scripting Define Symbols) quando encontra `Firebase.Analytics.dll` no projeto, e desliga se ele sumir. Também tira os plugins do Firebase importados em `Assets/` do build WebGL.
- Na inicialização (`GameUI`, logo antes de `RewardedAds.Begin()`, para o Firebase já existir quando o UMP repassar o consentimento), `GameAnalytics.Begin()` chama `FirebaseApp.CheckAndFixDependenciesAsync()`. Eventos que acontecem antes da resposta esperam numa fila pequena; se o Firebase falhar, o analytics fica desligado e o jogo segue.

## Eventos

| Evento | Parâmetros | Quando |
| --- | --- | --- |
| `first_open` | (automático) | Primeira abertura do app, registrada pelo próprio Firebase. Também são automáticos `session_start`, `user_engagement`, `app_update`. |
| `building_purchase` | `building_id` (chave em `GameDefs`), `count` (quantos nesta compra), `owned` (total depois da compra) | Compra de construção na loja. |
| `golden_bone_collected` | `effect`: `lucky`, `frenzy` ou `click_frenzy` | Toque no osso dourado. |
| `money_bag_opened` | | Toque na sacola de moedas (abre o anúncio recompensado). |
| `rewarded_ad_watched` | `placement`: `money_bag`, `welcome_back` ou `daily_reward` | Anúncio recompensado assistido até o fim e pago. |
| `welcome_back_shown` | `away_minutes` (minutos pagos, até o limite offline), `capped` (1 se ficou fora mais que o limite) | A tela de "bem-vindo de volta" abriu (ao abrir o app ou ao voltar do segundo plano). |
| `welcome_back_double_tap` | | Toque em "Dobrar com anúncio" na tela de boas-vindas. Taxa de toque = este evento / `welcome_back_shown`. |
| `daily_reward_claimed` | `day` (1 a 7, dia da sequência), `streak_broken` (1 se a sequência recomeçou porque o jogador pulou um dia) | A recompensa diária foi recebida (ela é paga quando a tela abre). Tamanho das sequências = distribuição de `day`. |
| `daily_reward_double_tap` | `day` | Toque em "Dobrar com anúncio" na tela da recompensa diária. |
| `prestige` | `ossos_gained`, `ascensions` (contando este) | Renascimento confirmado. |

Para ver D1/D7: Firebase > Analytics > Retenção usa o `first_open` automático. Para cortar por evento (ex.: retenção de quem renasceu), crie audiências ou use o export para o BigQuery.

## Instalar (uma vez, no Windows)

1. **SDK:** baixe o Firebase Unity SDK em https://firebase.google.com/download/unity, descompacte e importe `FirebaseAnalytics.unitypackage` (Assets > Import Package > Custom Package). Na janela de importação, **desmarque a pasta `ExternalDependencyManager`**: o projeto já tem o EDM pelo Package Manager (`com.unity.external-dependency-manager`), o mesmo que o AdMob usa.
2. **google-services.json:** no console do Firebase, abra o projeto que o jogo antigo usava (ou crie um), confira que existe um app Android com o pacote `com.cachorrocaramelo.clicker` e baixe o `google-services.json` dele. Coloque em `Assets/google-services.json`. O Firebase gera a partir dele `Assets/Plugins/Android/FirebaseApp.androidlib`; os dois podem ir para o repositório (as chaves do arquivo vão dentro do app publicado de qualquer forma).
3. **Dependências Android:** Assets > External Dependency Manager > Android Resolver > Force Resolve. Isso acrescenta o `firebase-analytics` ao `Assets/Plugins/Android/mainTemplate.gradle`.
4. Confira em Player Settings > Android > Scripting Define Symbols que apareceu `FIREBASE_ANALYTICS`. Com o build target em **Android**, rode `unity recompile` e confira que não há erros: com o target em WebGL o código do Firebase nem é compilado, então um recompile em WebGL não testa nada dele.
5. **Testar no celular:** gere o APK de debug (veja `CLAUDE.md`), instale e rode `adb shell setprop debug.firebase.analytics.app com.cachorrocaramelo.clicker`. Os eventos aparecem em Firebase > Analytics > DebugView em segundos (sem isso, demoram horas para aparecer nos relatórios). Para desligar: `adb shell setprop debug.firebase.analytics.app .none.`.
6. **WebGL:** volte o build target para WebGL e gere o build, para conferir que continua compilando e rodando sem Firebase.

## Antes de publicar

- Play Console > Conteúdo do app > **Segurança dos dados**: declarar coleta de "Interações com o app" e identificadores do dispositivo para analytics.
- Consentimento: o jogo já mostra o formulário do UMP (AdMob) para quem está na Europa. O UMP só repassa a escolha ao Firebase Analytics (consent mode) se o consent mode estiver ligado no AdMob (Privacidade e mensagens > GDPR) e o Firebase for iniciado antes do UMP, que é a ordem em `GameUI`. Antes de lançar para esses países, confira isso, o que ainda não foi testado.
- Export para o BigQuery: Firebase > Configurações do projeto > Integrações > BigQuery, se quiser consultar os eventos crus.
