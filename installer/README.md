# Instalador Lite v2

Windows x64, .NET Framework 4.8 (presente no Windows 10/11). Não inclui Java ou mods no executável.

Execute `powershell -ExecutionPolicy Bypass -File build.ps1` nesta pasta para compilar com o compilador do Windows. O SDK do .NET não é necessário. O executável não exige administrador.

O catálogo `release.as` é a referência assinada da versão 0.10.0; a consulta de atualizações usa `canal-v2/canal.as`. A chave privada permanece apenas no armazenamento local protegido do administrador e não é distribuída.

O catálogo legado `catalog.json` e `RemoteBase` permitem reaproveitar downloads por faixa da base 0.7.0. Preserve o instalador completo 0.7.0 no Release original. O catálogo novo permite URLs HTTPS assinadas por arquivo e verifica SHA-512; isso permite anexos maiores que 100 MiB nos Releases sem armazenar os JARs no Git.

Java: Eclipse Temurin 21 x64 oficial, SHA-256 verificado, extração local, sem alterar PATH ou Java global. NeoForge: instalador 21.1.268 oficial, SHA-512 verificado. As versões e fontes estão em `bootstrap.json`.

Prism: prepara o componente NeoForge e Java da instância; Jogar usa `--dir` e `--launch`. O Prism conclui bibliotecas e autenticação no primeiro início. Outros launchers: prepara o layout padrão e abre o launcher; formatos próprios exigem seleção/importação do perfil.

Os testes e limites estão no guia do instalador anexado ao Release v0.10.0.

## TLauncher

Feche o launcher e escolha TLauncher. Se o caminho não for detectado, use o ícone de pasta do TL para localizar a raiz do jogo, depois selecione essa pasta ou versions no instalador. A versão local Abyssal-Souls fica em versions/Abyssal-Souls. Atualize a lista do TL e confirme que a pasta do jogo corresponde à versão. Se o TL usar a pasta global para versões locais, crie um perfil isolado NeoForge 21.1.268 no TL MODS e selecione a pasta desse perfil no instalador. Configure Java 21 no TL se necessário. O botão abre o launcher para escolha do perfil. O instalador não modifica autenticação nem fornece contas.

Teste em pasta isolada com caminho personalizado e instalação completa dos 181 JARs. A abertura no próprio TLauncher ainda não foi validada.
