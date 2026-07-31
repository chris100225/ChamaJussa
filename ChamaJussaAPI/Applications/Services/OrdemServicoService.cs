using ChamaJussaAPI.Domains;
using ChamaJussaAPI.DTOs.OrdemServicoDto;
using ChamaJussaAPI.Exceptions;
using ChamaJussaAPI.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace ChamaJussaAPI.Applications.Services
{
    public class OrdemServicoService
    {
        private readonly IOrdemServicoRepository _repository;
        private readonly IStorageService _storageService;

        public OrdemServicoService(IOrdemServicoRepository repository, IStorageService storageService)
        {
            _repository = repository;
            _storageService = storageService;
        }

        private static LerOrdemServicoDto ConverterParaDto(OrdemDeServico os) => new LerOrdemServicoDto
        {
            OsId = os.OSID,
            NomeItem = os.NomeItem,
            Solicitante = os.Solicitante,
            SolicitanteNome = os.SolicitanteNavigation?.Nome,
            DtCriacao = os.DT_Criacao,
            LocalizacaoId = os.LocalizacaoID,
            LocalizacaoNome = os.Localizacao != null ? $"{os.Localizacao.Nome} (Andar: {os.Localizacao.Andar})" : null,
            Descricao = os.Descricao,
            Imagem = os.Imagem != null ? $"data:image/jpeg;base64" : null,             // fallback 
            StatusId = os.StatusOrdemID,
            StatusNome = os.StatusOrdem?.Nome,
            FilaId = os.FilaID,
            FilaNome = os.Fila?.Nome
        };

        public IStorageService Get_storageService1()
        {
            return _storageService;
        }

        public async Task<LerOrdemServicoDto> AdicionarAsync(CriarOrdemServicoDto osDto, Guid usuarioId, IStorageService _storageService1)
        {
            if (string.IsNullOrWhiteSpace(osDto.NomeItem))
            {
                throw new DomainException("Nome do item é obrigatório.");
            }

            if (string.IsNullOrWhiteSpace(osDto.Descricao))
            {
                throw new DomainException("Descrição é obrigatória.");
            }

            if (osDto.LocalizacaoId.HasValue && !_repository.LocalizacaoExiste(osDto.LocalizacaoId.Value))
            {
                throw new DomainException("A localização informada não existe.");
            }

            // Realiza upload no Supabase Storage se a imagem for fornecida
            string? urlImagem = null;
            if (osDto.Imagem != null && osDto.Imagem.Length > 0)
            {
                urlImagem = await _storageService.UploadImagemAsync(osDto.Imagem);
            }

            int statusIdInicial = _repository.ObterStatusInicialId();
            int? filaIdInicial = _repository.ObterFilaInicialId();

            OrdemDeServico os = new OrdemDeServico
            {
                NomeItem = osDto.NomeItem,
                Solicitante = usuarioId,
                DT_Criacao = DateTime.Now,
                LocalizacaoID = osDto.LocalizacaoId,
                Descricao = osDto.Descricao,
                Imagem = urlImagem,
                StatusOrdemID = statusIdInicial,
                FilaID = filaIdInicial
            };

            _repository.Adicionar(os);

            // Recarrega a OS do banco de dados para popular as entidades navegacionais
            var osBanco = _repository.ObterPorId(os.OSID);
            return osBanco != null ? ConverterParaDto(osBanco) : ConverterParaDto(os);
        }

        public List<LerOrdemServicoDto> ListarPorUsuario(Guid usuarioId)
        {
            List<OrdemDeServico> ordens = _repository.ListarPorUsuario(usuarioId);
            return ordens.Select(os => ConverterParaDto(os)).ToList();
        }

        public LerOrdemServicoDto ObterPorId(int id)
        {
            OrdemDeServico? os = _repository.ObterPorId(id);
            if (os == null)
            {
                throw new DomainException("Ordem de serviço não encontrada.");
            }
            return ConverterParaDto(os);
        }

        public string? ObterImagem(int id)
        {
            OrdemDeServico? os = _repository.ObterPorId(id);
            if (os == null)
            {
                throw new DomainException("Ordem de serviço não encontrada.");
            }
            return os.Imagem;
        }

        private static bool IsStatusAberto(OrdemDeServico os)
        {
            if (os.StatusOrdem != null && !string.IsNullOrWhiteSpace(os.StatusOrdem.Nome))
            {
                return string.Equals(os.StatusOrdem.Nome, "Aberto", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(os.StatusOrdem.Nome, "Aberta", StringComparison.OrdinalIgnoreCase);
            }
            return os.StatusOrdemID == 1;
        }

        public async Task<LerOrdemServicoDto> EditarAsync(int id, EditarOrdemServicoDto dto)
        {
            OrdemDeServico? os = _repository.ObterPorId(id);
            if (os == null)
            {
                throw new DomainException("Ordem de serviço não encontrada.");
            }

            if (!IsStatusAberto(os))
            {
                throw new DomainException("A Ordem de Serviço não pode ser editada pois seu status já foi modificado.");
            }

            if (!string.IsNullOrWhiteSpace(dto.NomeItem))
            {
                os.NomeItem = dto.NomeItem;
            }

            if (!string.IsNullOrWhiteSpace(dto.Descricao))
            {
                os.Descricao = dto.Descricao;
            }

            if (dto.LocalizacaoId.HasValue)
            {
                if (!_repository.LocalizacaoExiste(dto.LocalizacaoId.Value))
                {
                    throw new DomainException("A localização informada não existe.");
                }
                os.LocalizacaoID = dto.LocalizacaoId.Value;
            }

            if (dto.Imagem != null && dto.Imagem.Length > 0)
            {
                os.Imagem = await _storageService.UploadImagemAsync(dto.Imagem);
            }

            _repository.Atualizar(os);

            var osAtualizada = _repository.ObterPorId(os.OSID);
            return osAtualizada != null ? ConverterParaDto(osAtualizada) : ConverterParaDto(os);
        }

        public void Deletar(int id)
        {
            OrdemDeServico? os = _repository.ObterPorId(id);
            if (os == null)
            {
                throw new DomainException("Ordem de serviço não encontrada.");
            }

            if (!IsStatusAberto(os))
            {
                throw new DomainException("A Ordem de Serviço não pode ser excluída pois seu status já foi modificado.");
            }

            _repository.Deletar(os);
        }

        public LerOrdemServicoDto AtualizarStatus(int id, int statusId)
        {
            OrdemDeServico? os = _repository.ObterPorId(id);
            if (os == null)
            {
                throw new DomainException("Ordem de serviço não encontrada.");
            }

            if (!_repository.StatusExiste(statusId))
            {
                throw new DomainException("O status informado não existe.");
            }

            os.StatusOrdemID = statusId;
            _repository.Atualizar(os);

            var osAtualizada = _repository.ObterPorId(os.OSID);
            return osAtualizada != null ? ConverterParaDto(osAtualizada) : ConverterParaDto(os);
        }
    }
}
