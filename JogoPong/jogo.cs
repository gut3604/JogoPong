using System;
using System.Collections.Generic;
using System.Text;

namespace JogoPong
{
    public enum EstadoJogo { Parado, EmAndamento, Pausado, Finalizado }

    /// Controla regras, colisões, pontuação e a thread de processamento do jogo.
    public class Jogo
    {
        public const int Largura = 800;
        public const int Altura = 500;
        public const int PontosParaVencer = 5;
        private const int IntervaloMs = 16; // ~60 quadros por segundo

        public Bola Bola { get; }
        public Jogador Jogador1 { get; }
        public Jogador Jogador2 { get; }

        
        public object Trava { get; } = new();

        public event Action? Atualizado;
        public event Action<Jogador>? PartidaEncerrada;

        private Thread? _thread;
        private readonly ManualResetEventSlim _pausa = new(false); // aberto = rodando, fechado = pausado
        private volatile bool _encerrar;
        private volatile EstadoJogo _estado = EstadoJogo.Parado;
        private volatile int _direcao1;
        private volatile int _direcao2;

        public EstadoJogo Estado => _estado;

        public Jogo(string nome1, string nome2)
        {
            Jogador1 = new Jogador(nome1, new Raquete(20, Altura));
            Jogador2 = new Jogador(nome2, new Raquete(Largura - 20 - Raquete.Largura, Altura));
            Bola = new Bola(Largura / 2f, Altura / 2f);
        }

        // ---------- Controle da thread ----------

        public void Iniciar()
        {
            if (_estado == EstadoJogo.EmAndamento) return;
            if (_estado == EstadoJogo.Finalizado) Reiniciar();

            if (_thread == null || !_thread.IsAlive)
            {
                _encerrar = false;
                _thread = new Thread(LoopDoJogo) { IsBackground = true, Name = "ThreadJogo" };
                _thread.Start();
            }

            _estado = EstadoJogo.EmAndamento;
            _pausa.Set(); // libera a thread
        }

        public void Pausar()
        {
            if (_estado != EstadoJogo.EmAndamento) return;
            _estado = EstadoJogo.Pausado;
            _pausa.Reset(); // a thread bloqueia em _pausa.Wait()
        }

        public void Retomar()
        {
            if (_estado != EstadoJogo.Pausado) return;
            _estado = EstadoJogo.EmAndamento;
            _pausa.Set();
        }

        public void Reiniciar()
        {
            _pausa.Reset();
            lock (Trava)
            {
                Jogador1.ZerarPontos();
                Jogador2.ZerarPontos();
                Jogador1.Raquete.Reposicionar();
                Jogador2.Raquete.Reposicionar();
                Bola.Reposicionar(Largura / 2f, Altura / 2f);
                _estado = EstadoJogo.Parado;
            }
            Atualizado?.Invoke();
        }

        public void Encerrar()
        {
            _encerrar = true;
            _pausa.Set();           // acorda a thread caso esteja pausada
            _thread?.Join(1000);    // aguarda o término
        }

        public void DefinirDirecao(int jogador, int direcao)
        {
            if (jogador == 1) _direcao1 = direcao;
            else _direcao2 = direcao;
        }

        // ---------- Loop da thread ----------

        private void LoopDoJogo()
        {
            while (!_encerrar)
            {
                _pausa.Wait();
                if (_encerrar) break;

                Jogador? vencedor;
                lock (Trava)
                {
                    vencedor = AtualizarEstado();
                }

                Atualizado?.Invoke();
                if (vencedor != null) PartidaEncerrada?.Invoke(vencedor);

                Thread.Sleep(IntervaloMs);
            }
        }

        // ---------- Regras e colisões ----------

        private Jogador? AtualizarEstado()
        {
            Jogador1.Raquete.Mover(_direcao1, Altura);
            Jogador2.Raquete.Mover(_direcao2, Altura);
            Bola.Mover();

            // Bordas superior e inferior
            if (Bola.Y <= 0)
            {
                Bola.DefinirY(0);
                if (Bola.VelocidadeY < 0) Bola.InverterY();
            }
            else if (Bola.Y + Bola.Tamanho >= Altura)
            {
                Bola.DefinirY(Altura - Bola.Tamanho);
                if (Bola.VelocidadeY > 0) Bola.InverterY();
            }

            // Raquetes
            ColidirComRaquete(Jogador1.Raquete, esquerda: true);
            ColidirComRaquete(Jogador2.Raquete, esquerda: false);

            // Pontuação
            if (Bola.X + Bola.Tamanho < 0) return Pontuar(Jogador2);
            if (Bola.X > Largura) return Pontuar(Jogador1);
            return null;
        }

        private void ColidirComRaquete(Raquete r, bool esquerda)
        {
            if (!Bola.Limites.IntersectsWith(r.Limites)) return;

            if (esquerda && Bola.VelocidadeX < 0)
                Bola.DefinirX(r.X + Raquete.Largura);
            else if (!esquerda && Bola.VelocidadeX > 0)
                Bola.DefinirX(r.X - Bola.Tamanho);
            else
                return;

            Bola.InverterX();
            Bola.Acelerar(1.05f);

            // O ponto de contato altera o ângulo da bola
            float centroBola = Bola.Y + Bola.Tamanho / 2f;
            float centroRaquete = r.Y + Raquete.Altura / 2f;
            float relativo = (centroBola - centroRaquete) / (Raquete.Altura / 2f);
            Bola.DefinirVelocidadeY(relativo * 6f);
        }

        private Jogador? Pontuar(Jogador jogador)
        {
            jogador.Pontuar();

            if (jogador.Pontos >= PontosParaVencer)
            {
                _estado = EstadoJogo.Finalizado;
                _pausa.Reset();
                return jogador;
            }

            Bola.Reposicionar(Largura / 2f, Altura / 2f);
            return null;
        }
    }
}
