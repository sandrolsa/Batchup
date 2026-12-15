using System.Globalization;
using System.IO;
using System.Text;
using Batchup.Models;

namespace Batchup.Utils.Helpers
{
    public class BatchFileGenerator
    {
        public void CriarArquivoBat(ConfigConexaoModel conexao, ConfigBackupModel config, string destino)
        {
            string conteudo = GerarConteudoBat(conexao, config);

            // Grava na página de código OEM (ex.: 850 em pt-BR); o próprio .bat executa "chcp" para ela,
            // garantindo que o cmd leia acentos de caminhos corretamente em qualquer console.
            var encoding = Encoding.GetEncoding(CodePage);

            if (File.Exists(destino))
                File.SetAttributes(destino, FileAttributes.Normal);
            File.WriteAllText(destino, conteudo, encoding);
        }

        private static int CodePage => CultureInfo.CurrentCulture.TextInfo.OEMCodePage;

        // Remove acentos e caracteres inválidos: usado em nomes de arquivos (.bat, .sql, .zip)
        public static string NomeArquivoSeguro(string nome)
        {
            var semAcento = new StringBuilder();
            foreach (var c in (nome ?? string.Empty).Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                semAcento.Append(c < 128 ? c : '_');
            }

            var resultado = semAcento.ToString();
            foreach (var c in Path.GetInvalidFileNameChars())
                resultado = resultado.Replace(c, '_');
            foreach (var c in "%&^!()=;,'\"")
                resultado = resultado.Replace(c, '_');
            return resultado.Trim();
        }

        public string GerarConteudoBat(ConfigConexaoModel conexao, ConfigBackupModel config)
        {
            string backup = Escapar(ComBarraFinal(config.LocalBackup));
            string copia = Escapar(ComBarraFinal(config.LocalCopia));

            string conteudo = $@"@ECHO OFF
SETLOCAL
chcp {CodePage} > nul
:: Gerado pelo Batchup. O mysqldump e o 7-Zip ficam (ocultos) na mesma pasta deste arquivo.
cd /d ""%~dp0""

:: ========= CONFIGURACOES =========
:: =========== CONEXAO ===========
set ""SERVIDOR={Escapar(conexao.Servidor)}""
set ""PORTA={Escapar(conexao.Porta)}""
set ""USUARIO={Escapar(conexao.Usuario)}""
set ""SENHA={Escapar(conexao.Senha)}""
set ""BANCO={Escapar(conexao.Banco)}""

:: =========== NOME-ARQUIVO ===========
set ""EMPRESA={NomeArquivoSeguro(config.Empresa)}""
set ""CAIXA={config.Caixa}""
set ""DIAS={config.Dias}""

:: =========== LOCAIS ===============
set ""BACKUP={backup}""
set ""COPIA={copia}""
set ""LOG=%BACKUP%batchup.log""

:: ========= PARAMETROS ============
:: Data/hora independente do formato regional do Windows
set ""STAMP=""
for /f ""delims="" %%i in ('powershell -NoProfile -Command ""Get-Date -Format yyyy-MM-dd-HH\hmm\m""') do set ""STAMP=%%i""
if not defined STAMP (
 for /f ""tokens=1-3 delims=/"" %%a in (""%date%"") do set ""STAMP=%%c-%%b-%%a""
)
set ""FILE=%EMPRESA%-CX%CAIXA%_%STAMP%""

if not exist ""%BACKUP%"" mkdir ""%BACKUP%""
echo [%date% %time%] Iniciando backup %FILE% >> ""%LOG%""

:: ========= DUMP ============
if defined SENHA (
 ""%~dp0mysqldump.exe"" -h ""%SERVIDOR%"" -P %PORTA% -u ""%USUARIO%"" ""-p%SENHA%"" --ssl-mode=DISABLED --routines --triggers --events --result-file=""%BACKUP%%FILE%.sql"" ""%BANCO%"" 2>> ""%LOG%""
) else (
 ""%~dp0mysqldump.exe"" -h ""%SERVIDOR%"" -P %PORTA% -u ""%USUARIO%"" --ssl-mode=DISABLED --routines --triggers --events --result-file=""%BACKUP%%FILE%.sql"" ""%BANCO%"" 2>> ""%LOG%""
)
if errorlevel 1 goto erro_dump

:: ========= COMPACTACAO ============
""%~dp07z.exe"" a -tzip -y ""%BACKUP%%FILE%.zip"" ""%BACKUP%%FILE%.sql"" -sdel > nul 2>> ""%LOG%""
if errorlevel 1 goto erro_zip

:: ========= LIMPEZA (backups com mais de %DIAS% dias) ============
pushd ""%BACKUP%"" && (
 forfiles /m ""%EMPRESA%-CX%CAIXA%_*.zip"" /d -%DIAS% /c ""cmd /c del /q @path"" > nul 2>&1
 popd
)

:: ========= COPIA ============
if not defined COPIA goto fim
if not exist ""%COPIA%"" mkdir ""%COPIA%""
copy /y ""%BACKUP%%FILE%.zip"" ""%COPIA%"" > nul 2>> ""%LOG%""
if errorlevel 1 echo [%date% %time%] ERRO ao copiar para a pasta de copia>> ""%LOG%""
pushd ""%COPIA%"" && (
 forfiles /m ""%EMPRESA%-CX%CAIXA%_*.zip"" /d -%DIAS% /c ""cmd /c del /q @path"" > nul 2>&1
 popd
)
goto fim

:erro_dump
echo [%date% %time%] ERRO no mysqldump>> ""%LOG%""
if exist ""%BACKUP%%FILE%.sql"" del /q ""%BACKUP%%FILE%.sql""
ENDLOCAL
exit /b 1

:erro_zip
echo [%date% %time%] ERRO ao compactar com o 7-Zip>> ""%LOG%""
ENDLOCAL
exit /b 2

:fim
echo [%date% %time%] Backup concluido: %FILE%.zip >> ""%LOG%""
ENDLOCAL
exit /b 0
";
            // Garante CRLF, independente das quebras de linha deste arquivo-fonte
            return conteudo.Replace("\r\n", "\n").Replace("\n", "\r\n");
        }

        // Em um .bat o caractere % precisa ser duplicado para ser literal
        private static string Escapar(string valor)
        {
            return (valor ?? string.Empty).Replace("%", "%%");
        }

        private static string ComBarraFinal(string caminho)
        {
            if (string.IsNullOrWhiteSpace(caminho))
                return string.Empty;
            caminho = caminho.Trim();
            return caminho.EndsWith("\\") ? caminho : caminho + "\\";
        }
    }
}
