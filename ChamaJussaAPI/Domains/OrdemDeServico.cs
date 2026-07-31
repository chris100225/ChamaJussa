using System;
using System.Collections.Generic;

namespace ChamaJussaAPI.Domains;

public partial class OrdemDeServico
{
    public int OSID { get; set; }

    public string NomeItem { get; set; } = string.Empty;

    public DateTime DT_Criacao { get; set; }

    public string Descricao { get; set; } = string.Empty;

    public string? Imagem { get; set; } = null!;

    public Guid? Solicitante { get; set; }

    public int? LocalizacaoID { get; set; }

    public int? StatusOrdemID { get; set; }

    public int? FilaID { get; set; }

    public virtual Fila? Fila { get; set; }

    public virtual Localizacao? Localizacao { get; set; }

    public virtual Usuario? SolicitanteNavigation { get; set; }

    public virtual StatusOrdem? StatusOrdem { get; set; }
}
