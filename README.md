# Ninja-Hero-3D

Projeto diagnóstico Hero10 para **Unity 2022.3.62f3**. O repositório contém scripts, metadados e a configuração inicial do projeto. Os arquivos originais ficam no pacote privado, em `NinjaData/`, que o Git ignora.

## Validação local

1. Abra a raiz do repositório no Unity Hub com o Editor 2022.3.62f3. Na primeira abertura, o Editor gera as configurações padrão que ainda faltam.
2. Disponibilize o `NinjaData` autorizado ao lado de `Assets`, ou defina `HERO10_DATA_DIR` com o caminho para essa pasta antes de iniciar o Editor. A rotina usa `catalogo.json`, `modelos.zip` e `animacoes.zip`.
3. Execute **Ninja → Preparar validacao Hero10 (Cloud)**. A rotina recria os modelos e as cenas nas pastas geradas, valida as animações e registra as dez cenas nas configurações de build. Reserve essas pastas para os arquivos gerados. O pacote de origem é lido sem alterações.
4. Confira `Logs/hero10_unity_animation_tests.txt` e o Console. O teste verifica os vínculos das curvas, a duração dos 30 clipes e 13 instantes por clipe, incluindo os extremos. A cada amostra ele verifica as transformações e os vértices calculados por `BakeMesh`. Use Play nas cenas diagnósticas para inspecionar visualmente `stand_zc`, `enter` e `idle` de cada personagem.

Para validar em modo batch com um Editor licenciado, sem gerar um executável:

```sh
Unity -batchmode -nographics -quit -projectPath "." \
  -executeMethod NinjaRecoveryWindow.PrepareHero10Cloud -logFile -
```

O menu **Ninja → Testar animacoes Hero10 importadas** repete a amostragem sobre os prefabs e clipes já gerados. As 390 amostras verificam a integridade numérica durante a reprodução no Editor. A fidelidade visual, os acessórios, os efeitos e o áudio exigem revisão própria.

## Unity Cloud Build Automation

- No Unity Cloud, vincule um projeto da sua organização ao GitHub. Para o alvo manual de validação, use a branch `main`, a raiz do repositório e Unity 2022.3.62f3. Mantenha o build automático desativado.
- Em **Advanced settings → Pre-Export Method**, configure `NinjaRecoveryWindow.PrepareHero10Cloud`. Use a lista de cenas do Editor, que o método preenche durante a preparação. [Métodos de pré-exportação](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process) · [Configuração de cenas](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/specify-the-scene-to-be-built)
- Antes de executar um build autorizado, disponibilize os dados por um canal privado aprovado pela organização. O ambiente de build deve ter acesso ao diretório `NinjaData/` ou à pasta indicada pela variável `HERO10_DATA_DIR`. A rotina encerra com erro se faltar algum arquivo. Mantenha credenciais, dados originais e resultados que incorporem esses dados fora do repositório público. [Variáveis de ambiente](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/environment-variables)
