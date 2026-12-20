# Abyssal Souls · Atualizações

## 0.12.0 · Marés do Fim

[Instalador de Windows com suporte a TL](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.12.0/Abyssal-Souls-Installer-0.11.0-TL.exe)

Feche o jogo e o launcher. Abra o instalador e confira a versão **0.12.0** no canal de atualizações antes de clicar em **Baixar e atualizar**. O nome do programa continua em 0.11.0. Quem já usa o instalador Lite v2 ou TL pode continuar com ele.

A atualização traz o Astrário do End, o Leviatã, uma baleia colossal e quatro capítulos de missões. Há efeitos luminosos durante o combate. Use **F9** para ajustar a intensidade.

No servidor, use `/tpa Nome` para pedir uma viagem e aceite ou recuse pelo chat. Use `/back` para voltar à posição anterior, inclusive depois de uma morte. Com `/sethome base` e `/home base`, você pode salvar e visitar até duas casas. Os teleportes respeitam as áreas protegidas e os requisitos de entrada no End.

O instalador preserva algumas configurações personalizadas. Para aplicar também os novos padrões de desempenho, faça backup da pasta config e use **Reparar**. O ajuste do afixo de execução é aplicado pelo servidor.

Para atualizar manualmente uma instalação **0.11.0** ou aplicar esse ajuste também em mundos locais, faça backup e extraia [o ZIP incremental](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.12.0/Abyssal-Souls-0.12.0-Cliente.zip) na pasta do jogo que contém mods e config. Mescle as pastas e substitua os arquivos do pacote. O ZIP depende da versão 0.11.0.

[Créditos e licenças dos componentes distribuídos na 0.11.0](https://github.com/gasth09/abyssal-souls-updates/releases/tag/v0.11.0)

## 0.11.0 · Órbitas do Firmamento

[Baixar o instalador para Windows x64 com suporte a TL](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.11.0/Abyssal-Souls-Installer-0.11.0-TL.exe)

Feche o jogo e use **Baixar e atualizar**. O instalador TL v2 anterior também recebe a versão pelo canal automático. O modo leve continua disponível.

A abertura agora tem anéis em 3D, runas no chão e partículas no centro do santuário. Para assistir, olhe para o centro da plataforma e mantenha o som geral ligado. A cena inclui um flash. O teste local usou o modpack completo e uma cópia do Firmamento. Não houve teste com grupos grandes ou com shaders externos.

Créditos a KilaBash e Low-Drag-MC pelos mods distribuídos sem alteração. [Photon 2.2.13](https://github.com/Low-Drag-MC/Photon) sob [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/), [KilaGraph](https://github.com/Low-Drag-MC/KilaGraph) sob MIT e [LDLib2 2.2.51](https://github.com/Low-Drag-MC/LDLib2/tree/668dca9) sob LGPL 3.0. Licenças e código correspondente de LDLib2 nos anexos da versão.

## 0.10.0 · O Ritual do Firmamento

[Baixar o instalador TL para Windows x64](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.10.0/Abyssal-Souls-Installer-0.10.0-TL.exe)

1. Feche o Minecraft e o launcher. Escolha a instalação do Abyssal Souls.
2. Use **Baixar e atualizar**. Quem já tem o instalador v2 com TL pode usar o mesmo canal.
3. No instalador novo, use **Ativar modo leve** depois de atualizar se quiser reduzir as opções gráficas. Suas teclas são preservadas e o arquivo anterior fica salvo ao lado de options.txt.

Java 21 x64 • Minecraft 1.21.1 • NeoForge 21.1.268. Para o TL, abra o launcher e selecione o perfil Abyssal-Souls. O launcher continua responsável pela conta e pela memória do Java.

O perfil leve usa 6 chunks de visão, 5 de simulação, gráficos rápidos e limite de 60 FPS. Novas instalações usam esse perfil. Mantenha shaders e Distant Horizons desligados em máquinas limitadas. O pacote completo ainda exige bastante memória. O teste de mundo local com 4,5 GB ficou limitado pela memória durante o carregamento do JEI.

O servidor traz proteção de aventura no Firmamento e no bunker, círculos de ritual, som, escurecimento e flash na travessia. A intensidade da mudança do campo de visão depende das opções de acessibilidade.

Mods de cliente adicionados • [More Culling](https://modrinth.com/mod/moreculling), [Dynamic FPS](https://modrinth.com/mod/dynamic-fps) e [BadOptimizations](https://modrinth.com/mod/badoptimizations). O código correspondente do More Culling acompanha os anexos. ServerCore ficou desativado na hospedagem após uma falha de inicialização.

SHA-256 do instalador `1b0c34aa92bc6c9df6f236f90528a95fa996b3ac7e88ea140d758c1f6f41a3ad`

## 0.9.0 · Atmosfera & Dragões

**[Baixar o instalador Lite v2 para Windows x64 — 2,66 MB](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.9.0/Abyssal-Souls-Installer-Lite-v2.exe)**

[Todos os downloads da 0.9.0](https://github.com/gasth09/abyssal-souls-updates/releases/tag/v0.9.0) · [Instruções do instalador](releases/0.9.0/LEIA-ME-INSTALADOR-v2.txt) · [Testes e limites](releases/0.9.0/Relatorio-de-testes.txt)

1. Feche o jogo e o launcher. Escolha uma instância ou pasta exclusiva no instalador.
2. Clique em **Baixar e instalar** ou **Baixar e atualizar**. O instalador detecta Java 21 de 64 bits e baixa quando faltar; também prepara o NeoForge 21.1.268.
3. Na tela de sucesso, escolha **Concluído** ou **Jogar**. No Prism, Jogar abre a instância certa e o launcher conclui os downloads que faltarem. Login pode ser necessário. Em outros launchers, selecione o perfil NeoForge no launcher aberto.

O Java fica na pasta do Abyssal Souls no usuário, sem exigir administrador ou alterar o Java global. O executável baixa os arquivos, verifica a assinatura do catálogo e os hashes. Os dados pessoais do jogador são preservados; ajustes do pack recebem backup.

**Estado dos testes:** servidor completo aprovado localmente, com 140 quests sem erros. Uma seleção de 35 mods entrou no mundo. O cliente completo não concluiu o JEI em dez minutos; uma sessão completa, shaders externos e desempenho na hospedagem ainda precisam de validação. A 0.9.0 é uma prévia por esse motivo.

Weather Glass, Reimagined Intro, Book of Dragons, God Wand, Aquamirae 7.2, Distant Horizons, Iris, Clapping Cat Meme, Cool Rain Reforged, Better Search e dependências incluídos. Dragões mais raros e efeitos/dano da varinha reduzidos. Saint’s Dragons ficou de fora pela ausência de arquivo disponível compatível com NeoForge 1.21.1.

A 0.9.0 requer cliente e servidor correspondentes. Pare o servidor e faça backup antes de atualizar. Os ZIPs de atualização 0.8.0 → 0.9.0 e os pacotes completos estão no Release.

**Instaladores antigos continuam no canal 0.8.0. Baixe o novo v2 acima para instalar ou atualizar para a 0.9.0.** A introdução tem um arquivo maior que 100 MiB; o novo canal usa anexos dos Releases para esses arquivos.

## Canal anterior


**[Baixar o instalador leve para Windows x64 (2,48 MB)](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.7.0/Abyssal-Souls-Installer-Lite.exe)**

Minecraft Java 1.21.1 · NeoForge 21.1.268 · Java 21

## Primeira atualização pelo novo canal

Baixe o instalador publicado no GitHub a partir da versão **0.7.0 — Above the Abyss**, mesmo que já tenha recebido uma cópia anterior da 0.7.0. A assinatura do canal mudou. Os instaladores anteriores permanecem no canal legado.

1. Feche o Minecraft e o launcher.
2. Abra o novo instalador e escolha a instância do Abyssal Souls.
3. Clique em **Atualizar**. Para começar do zero, escolha uma pasta exclusiva e clique em **Instalar**.

O instalador leve baixa os arquivos do cliente conforme necessário. Para buscar as próximas versões, abra esse mesmo arquivo com o canal oficial ativado. Se você desativou a consulta, entre em **Atualizações**, escolha **Canal oficial** e confirme. O instalador verifica a assinatura do catálogo e o SHA-512 dos arquivos.

[Canal oficial](estavel/canal.txt) · [Histórico de versões](https://github.com/gasth09/abyssal-souls-updates/releases)

Para uma cópia offline, use o [instalador completo (906 MB)](https://github.com/gasth09/abyssal-souls-updates/releases/download/v0.7.0/Abyssal-Souls-Installer-0.7.0.exe). Mantenha esse arquivo disponível na versão 0.7.0, pois o instalador leve utiliza seus arquivos como base. O ZIP de código do GitHub contém apenas dados do atualizador.
