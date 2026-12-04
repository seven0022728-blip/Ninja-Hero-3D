# Ninja-Hero-3D

Projeto diagnóstico Hero10 para **Unity 2022.3.62f3**. O repositório contém scripts, metadados e a configuração inicial do projeto. Os arquivos originais ficam no pacote privado, em `NinjaData/`, que o Git ignora.

## Fase 40 · Validação local

1. Abra a raiz do repositório no Unity Hub com o Editor 2022.3.62f3. Na primeira abertura, o Editor gera as configurações padrão que ainda faltam.
2. Disponibilize o `NinjaData` autorizado ao lado de `Assets`, ou defina `HERO10_DATA_DIR` com o caminho para essa pasta antes de iniciar o Editor. A rotina usa `catalogo.json`, `modelos.zip` e `animacoes.zip`.
3. Execute **Ninja → Preparar validacao Hero10 (Cloud)**. A rotina recria os modelos e as cenas nas pastas geradas, valida as animações e acrescenta as dez cenas diagnósticas à lista do Editor. As cenas das outras fases mantêm a ordem e o estado de ativação. Reserve essas pastas para os arquivos gerados. O pacote de origem é lido sem alterações.
4. Confira `Logs/hero10_unity_animation_tests.txt` e o Console. O teste verifica os vínculos das curvas, a duração dos 30 clipes e 13 instantes por clipe, incluindo os extremos. A cada amostra ele verifica as transformações e os vértices calculados por `BakeMesh`. Use Play nas cenas diagnósticas para inspecionar visualmente `stand_zc`, `enter` e `idle` de cada personagem.

Para validar em modo batch com um Editor licenciado, sem gerar um executável:

```sh
Unity -batchmode -nographics -quit -projectPath "." \
  -executeMethod NinjaRecoveryWindow.PrepareHero10Cloud -logFile -
```

O menu **Ninja → Testar animacoes Hero10 importadas** repete a amostragem sobre os prefabs e clipes já gerados. As 390 amostras verificam a integridade numérica durante a reprodução no Editor. A fidelidade visual, os acessórios, os efeitos e o áudio exigem revisão própria.

## Fase 40 · Unity Cloud Build Automation pelo celular

### Armazenamento privado

Em armazenamento privado autorizado pela organização, use o ZIP original `Ninja_Hero10_Projeto_Codex.zip`, sem recomprimir. Gere uma URL HTTPS de leitura temporária, direta para esse objeto. Uma página de visualização ou um link que redireciona não serve como download. Mantenha o objeto privado e restrinja o acesso ao painel do projeto a quem pode usar esses dados. Insira a URL apenas no painel do alvo quando for usar o ambiente autorizado.

O script de pré-build confere o SHA-256 do ZIP e extrai somente os seis arquivos de `NinjaData/` para uma pasta temporária privada no agente. Ele fornece a pasta ao Editor pela variável `HERO10_DATA_DIR`. Os arquivos do ZIP não são alterados. No ambiente local, o Editor continua aceitando `NinjaData/` na raiz.

### Configuração do alvo

1. No navegador do celular, abra o [Unity Dashboard](https://cloud.unity.com/) e selecione a organização e o projeto Hero10. Se o menu lateral estiver escondido, abra o menu ou use a versão para computador do navegador.
2. Abra **Development → Build Automation → Configurations**. Na primeira configuração, toque em **Get started → Source control**, selecione **Git** e use `https://github.com/seven0022728-blip/Ninja-Hero-3D.git`. Salve a origem. O código está em um repositório público. [Conectar o repositório](https://docs.unity.com/en-us/build-automation/get-started-with-build-automation/connect-your-version-control-system)
3. Em **Target setup**, crie um alvo separado chamado `Hero10 Fase 40 — Android Diagnóstico`. Preencha **Branch** com `hero10/fase-40-cloud`, deixe **Project subfolder path** vazio e use **Unity version** `2022.3.62f3`. Se usar **Auto detect Unity version**, confira se o painel aponta para a mesma versão. Selecione **Android**, um builder **macOS** disponível para essa versão, **No cache** e **Auto-generated debug keystore**. Deixe **Build app bundles (.aab)** desativado para gerar APK de diagnóstico quando houver autorização. [Configuração do alvo](https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview) · [Credenciais Android](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-android-application)
4. Em **Scheduling**, mantenha **Auto-build** desativado e deixe o alvo sem agendamentos. Escolha a opção de salvar a configuração, sem selecionar **Build**. [Configuração de agendamentos](https://docs.unity.com/en-us/build-automation/run-builds/run-builds-automatically)
5. No lápis de edição do alvo, abra **Advanced Settings** e preencha:

   | Campo | Valor |
   | --- | --- |
   | **Script hooks → Pre-Build Script** | `scripts/unity-cloud/pre-build.sh` |
   | **Script hooks → Pre-Export Method** | `NinjaRecoveryWindow.PrepareHero10Cloud` |
   | **Scenes** | Lista padrão do Editor. Deixe a lista personalizada vazia. |
   | **Environment variables → HERO10_ARCHIVE_SHA256** | `92c4366cd797df5e6d8dc385fc4d1db708972a07bbc80d7eb1646e72a8a0ff21` |
   | **Environment variables → HERO10_ARCHIVE_URL** | URL HTTPS de leitura temporária do ZIP privado. |

   Toque em **Apply → Save Changes**. Na pré-exportação, o Editor valida as 390 amostras e registra só as cenas diagnósticas para esse alvo. [Scripts de build](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process) · [Variáveis do alvo](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/environment-variables)
6. Em **Build Automation → Settings → General**, mantenha **Automatic build sharing** desativado. O APK de diagnóstico incorporaria os recursos originais. [Compartilhamento de resultados](https://docs.unity.com/en-us/build-automation/check-build-results/overview)

Para obter o resultado real sem iniciar um build no Unity Cloud, use o Editor licenciado e o comando de validação local acima. O resultado esperado é `PASS: 30 clipes / 390 poses` no Console e no arquivo de relatório. Se o teste falhar, o relatório indica o ponto da falha e a rotina encerra com erro.
