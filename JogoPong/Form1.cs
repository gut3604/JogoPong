using JogoPong;
using System.Drawing.Drawing2D;

namespace JogoPong;

///Painel de desenho com buffer duplo e foco para teclado (evita flicker e navegação por setas).
public class CampoPanel : Panel
{
    public CampoPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint |
                 ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        TabStop = true;
    }

    protected override bool IsInputKey(Keys keyData) => true;
}

///Formulário principal: interface gráfica e interação com o usuário.
public partial class Form1 : Form
{
    private readonly Jogo _jogo = new("Jogador 1", "Jogador 2");

    private CampoPanel _campo = null!;
    private Label _lblPlacar = null!;
    private Label _lblStatus = null!;
    private Button _btnIniciar = null!;
    private Button _btnPausar = null!;
    private Button _btnReiniciar = null!;

    private bool _w, _s, _cima, _baixo;

    public Form1()
    {
        InitializeComponent();
        ConstruirInterface();

        _jogo.Atualizado += AoAtualizar;
        _jogo.PartidaEncerrada += AoEncerrarPartida;
        FormClosing += (_, _) => _jogo.Encerrar(); // encerra a thread ao fechar
    }

    private void ConstruirInterface()
    {
        Text = "Pong - C# com Threads";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(30, 30, 30);
        ClientSize = new Size(Jogo.Largura + 20, Jogo.Altura + 90);
        KeyPreview = true;

        _btnIniciar = CriarBotao("Iniciar", 10, (_, _) =>
        {
            _jogo.Iniciar();
            _btnPausar.Text = "Pausar";
            _lblStatus.Text = "";
            _campo.Focus();
        });

        _btnPausar = CriarBotao("Pausar", 120, (_, _) =>
        {
            if (_jogo.Estado == EstadoJogo.EmAndamento)
            {
                _jogo.Pausar();
                _btnPausar.Text = "Retomar";
                _lblStatus.Text = "PAUSADO";
            }
            else if (_jogo.Estado == EstadoJogo.Pausado)
            {
                _jogo.Retomar();
                _btnPausar.Text = "Pausar";
                _lblStatus.Text = "";
            }
            _campo.Focus();
        });

        _btnReiniciar = CriarBotao("Reiniciar", 230, (_, _) =>
        {
            _jogo.Reiniciar();
            _btnPausar.Text = "Pausar";
            _lblStatus.Text = "Pressione Iniciar";
            _campo.Focus();
        });

        _lblPlacar = new Label
        {
            AutoSize = false,
            Size = new Size(400, 40),
            Location = new Point(Jogo.Largura / 2 - 190, 8),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 20, FontStyle.Bold),
            ForeColor = Color.White
        };

        _lblStatus = new Label
        {
            AutoSize = false,
            Size = new Size(300, 25),
            Location = new Point(Jogo.Largura - 290, 50),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            ForeColor = Color.Gold,
            Text = "Pressione Iniciar"
        };

        var lblAjuda = new Label
        {
            AutoSize = true,
            Location = new Point(10, 55),
            ForeColor = Color.Silver,
            Text = "J1: W / S     J2: Seta Cima / Seta Baixo"
        };

        _campo = new CampoPanel
        {
            Location = new Point(10, 80),
            Size = new Size(Jogo.Largura, Jogo.Altura),
            BackColor = Color.Black
        };
        _campo.Paint += Desenhar;

        Controls.AddRange(new Control[] { _btnIniciar, _btnPausar, _btnReiniciar, _lblPlacar, _lblStatus, lblAjuda, _campo });
        AtualizarTela();
        _campo.Focus();
    }

    private Button CriarBotao(string texto, int x, EventHandler clique)
    {
        var b = new Button
        {
            Text = texto,
            Location = new Point(x, 10),
            Size = new Size(100, 35),
            TabStop = false,
            BackColor = Color.White
        };
        b.Click += clique;
        return b;
    }

    // ---------- Comunicação thread do jogo -> interface ----------

    private void AoAtualizar()
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(new Action(AtualizarTela)); }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    private void AoEncerrarPartida(Jogador vencedor)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            BeginInvoke(new Action(() =>
            {
                _lblStatus.Text = $"{vencedor.Nome} venceu!";
                _btnPausar.Text = "Pausar";
            }));
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    private void AtualizarTela()
    {
        _lblPlacar.Text = $"{_jogo.Jogador1.Pontos}  x  {_jogo.Jogador2.Pontos}";
        _campo.Invalidate();
    }

    // ---------- Desenho ----------

    private void Desenhar(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Black);

        using (var pen = new Pen(Color.Gray) { DashStyle = DashStyle.Dash })
            g.DrawLine(pen, Jogo.Largura / 2, 0, Jogo.Largura / 2, Jogo.Altura);

        lock (_jogo.Trava) // leitura consistente do estado
        {
            var r1 = _jogo.Jogador1.Raquete;
            var r2 = _jogo.Jogador2.Raquete;
            g.FillRectangle(Brushes.White, r1.X, r1.Y, Raquete.Largura, Raquete.Altura);
            g.FillRectangle(Brushes.White, r2.X, r2.Y, Raquete.Largura, Raquete.Altura);
            g.FillEllipse(Brushes.White, _jogo.Bola.X, _jogo.Bola.Y, Bola.Tamanho, Bola.Tamanho);
        }
    }

    // ---------- Teclado ----------

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (DefinirTecla(e.KeyCode, true)) e.Handled = true;
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (DefinirTecla(e.KeyCode, false)) e.Handled = true;
        base.OnKeyUp(e);
    }

    private bool DefinirTecla(Keys tecla, bool pressionada)
    {
        switch (tecla)
        {
            case Keys.W: _w = pressionada; break;
            case Keys.S: _s = pressionada; break;
            case Keys.Up: _cima = pressionada; break;
            case Keys.Down: _baixo = pressionada; break;
            default: return false;
        }
        _jogo.DefinirDirecao(1, (_w ? -1 : 0) + (_s ? 1 : 0));
        _jogo.DefinirDirecao(2, (_cima ? -1 : 0) + (_baixo ? 1 : 0));
        return true;
    }

}
