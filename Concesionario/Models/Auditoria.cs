namespace Concesionario.Models
{
    public class Auditoria
    {
        public int Id { get; set; }
        public string Usuario { get; set; }
        public string IP {  get; set; }
        public DateTime Fecha { get; set; }
        public string Ruta {  get; set; }
        public string Metodo { get; set; }
        public string Resultado { get; set; }
    }
}
