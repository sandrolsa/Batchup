namespace Batchup.Models
{
    public class ConfigConexaoModel
    {
        public string Servidor { get; set; } = string.Empty;
        public string Porta { get; set; } = "3306";
        public string Usuario { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public string Banco { get; set; } = string.Empty;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(Servidor) &&
                   uint.TryParse(Porta, out var porta) && porta > 0 && porta <= 65535 &&
                   !string.IsNullOrWhiteSpace(Usuario) &&
                   !string.IsNullOrWhiteSpace(Banco);
        }
    }
}