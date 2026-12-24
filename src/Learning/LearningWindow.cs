using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using Rectangle = System.Drawing.Rectangle;

namespace RSTGameTranslation.Learning
{
    /// <summary>
    /// The frozen screen. First the original texts stand out, then their translation is added under
    /// them. Clicking a text reads it aloud and shows the translation of that one text.
    /// </summary>
    public sealed class LearningWindow : Window
    {
        private static readonly Brush AccentBrush = Frozen(Color.FromRgb(0x5E, 0xE6, 0xF2));
        private static readonly Brush CardBrush = Frozen(Color.FromArgb(0xF2, 0x0B, 0x1B, 0x2B));
        private static readonly Brush OriginalBrush = Frozen(Color.FromRgb(0xA9, 0xE4, 0xEE));
        private static readonly Brush MachineBrush = Frozen(Color.FromRgb(0xFF, 0xD9, 0x8A));

        private readonly Rectangle _screen;
        private readonly bool _rightToLeft; // direction of the translation
        private readonly double _unit; // one pixel of a 1080p screen
        private readonly Canvas _canvas = new();
        private readonly Canvas _blockLayer = new();
        private readonly System.Windows.Shapes.Path _shade = new() { Fill = Frozen(Color.FromArgb(0x8C, 0, 0, 0)) };
        private readonly TextBlock _hint;
        private readonly HashSet<TextBlockItem> _revealed = new();

        private IReadOnlyList<TextBlockItem> _blocks = Array.Empty<TextBlockItem>();
        private bool _allRevealed;

        public event Action<TextBlockItem>? BlockClicked;

        public LearningWindow(System.Drawing.Bitmap image, Rectangle screen, bool rightToLeft = false)
        {
            _rightToLeft = rightToLeft;
            _screen = screen;
            _unit = image.Height / 1080.0;

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            Background = System.Windows.Media.Brushes.Black;
            WindowStartupLocation = WindowStartupLocation.Manual;

            _hint = new TextBlock
            {
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 17 * _unit,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = image.Width * 0.8,
            };
            var hintCard = new Border
            {
                Child = _hint,
                Background = CardBrush,
                CornerRadius = new CornerRadius(8 * _unit),
                Padding = new Thickness(16 * _unit, 8 * _unit, 16 * _unit, 8 * _unit),
            };
            hintCard.SizeChanged += (s, e) => Canvas.SetLeft(hintCard, (_canvas.Width - hintCard.ActualWidth) / 2);
            Canvas.SetTop(hintCard, 12 * _unit);

            _canvas.Width = image.Width;
            _canvas.Height = image.Height;
            _canvas.Children.Add(new System.Windows.Controls.Image { Source = ToSource(image), Width = image.Width, Height = image.Height });
            _canvas.Children.Add(_shade);
            _canvas.Children.Add(_blockLayer);
            _canvas.Children.Add(hintCard);
            // Image pixels are the units of the canvas, whatever the DPI of the monitor
            Content = new Viewbox { Child = _canvas, Stretch = Stretch.Fill };

            SourceInitialized += (s, e) => DpiHelper.PositionWindowPhysical(
                new WindowInteropHelper(this).Handle, _screen.X, _screen.Y, _screen.Width, _screen.Height);
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                    Close();
            };
        }

        public bool AllRevealed => _allRevealed;

        public void SetHint(string text) => _hint.Text = text;

        public void ShowBlocks(IReadOnlyList<TextBlockItem> blocks)
        {
            _blocks = blocks;
            Redraw();
        }

        public void RevealAll()
        {
            _allRevealed = true;
            Redraw();
        }

        /// <summary>Draws the window content into a PNG file, without showing the window.</summary>
        public void SavePng(string path)
        {
            var size = new System.Windows.Size(_canvas.Width, _canvas.Height);
            _canvas.Measure(size);
            _canvas.Arrange(new Rect(size));
            _canvas.UpdateLayout();
            _canvas.Arrange(new Rect(size)); // the hint is centred once its size is known
            _canvas.UpdateLayout();
            var target = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
            target.Render(_canvas);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(target));
            using FileStream file = File.Create(path);
            encoder.Save(file);
        }

        private void Redraw()
        {
            _blockLayer.Children.Clear();
            var full = new RectangleGeometry(new Rect(0, 0, _canvas.Width, _canvas.Height));
            var holes = new GeometryGroup { FillRule = FillRule.Nonzero };
            var placed = new List<Rect>();

            foreach (TextBlockItem block in _blocks)
            {
                double pad = 4 * _unit;
                var bounds = new Rect(block.X - pad, block.Y - pad, block.Width + 2 * pad, block.Height + 2 * pad);
                bool reveal = block.Translation != null && (_allRevealed || _revealed.Contains(block));
                if (!reveal)
                    holes.Children.Add(new RectangleGeometry(bounds));

                Border element = reveal ? CreateCard(block) : new Border
                {
                    Width = bounds.Width,
                    Height = bounds.Height,
                    Background = System.Windows.Media.Brushes.Transparent, // keeps the whole area clickable
                    BorderBrush = AccentBrush,
                    BorderThickness = new Thickness(Math.Max(1, _unit)),
                    CornerRadius = new CornerRadius(3 * _unit),
                };
                element.Cursor = Cursors.Hand;
                element.MouseLeftButtonUp += (s, e) =>
                {
                    if (!_revealed.Remove(block))
                        _revealed.Add(block);
                    Redraw();
                    BlockClicked?.Invoke(block);
                };

                Rect position = bounds;
                if (reveal)
                {
                    element.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
                    position = Place(new Rect(bounds.TopLeft, element.DesiredSize), placed);
                    placed.Add(position);
                    // A card moved by its neighbours, or wider than its text, stays readable on top
                    element.MouseEnter += (s, e) => System.Windows.Controls.Panel.SetZIndex(element, 1);
                    element.MouseLeave += (s, e) => System.Windows.Controls.Panel.SetZIndex(element, 0);
                }
                Canvas.SetLeft(element, position.X);
                Canvas.SetTop(element, position.Y);
                _blockLayer.Children.Add(element);
            }
            _shade.Data = _blocks.Count == 0 ? full : new CombinedGeometry(GeometryCombineMode.Exclude, full, holes);
        }

        private Border CreateCard(TextBlockItem block)
        {
            double fontSize = 15 * _unit;
            var text = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = _rightToLeft ? System.Windows.FlowDirection.RightToLeft : System.Windows.FlowDirection.LeftToRight,
                MaxWidth = Math.Max(block.Width + 12 * _unit, 300 * _unit),
                FontSize = fontSize,
            };
            text.Inlines.Add(new Run(block.Text) { Foreground = OriginalBrush, FontSize = fontSize * 0.85 });
            text.Inlines.Add(new LineBreak());
            text.Inlines.Add(new Run(block.Translation)
            {
                Foreground = block.Origin == TranslationOrigin.Machine ? MachineBrush : System.Windows.Media.Brushes.White,
                FontWeight = FontWeights.SemiBold,
            });
            return new Border
            {
                Child = text,
                MinWidth = block.Width + 8 * _unit, // covers the original, which the card repeats
                Background = CardBrush,
                BorderBrush = AccentBrush,
                BorderThickness = new Thickness(Math.Max(1, _unit)),
                CornerRadius = new CornerRadius(4 * _unit),
                Padding = new Thickness(6 * _unit, 2 * _unit, 6 * _unit, 3 * _unit),
            };
        }

        // Moves a card below the ones it would cover, then keeps it on the screen
        private Rect Place(Rect card, List<Rect> placed)
        {
            card.X = Math.Max(0, Math.Min(card.X, _canvas.Width - card.Width));
            foreach (Rect other in placed.OrderBy(r => r.Y))
            {
                if (card.X < other.Right && other.X < card.Right && card.Y < other.Bottom && other.Y < card.Bottom)
                    card.Y = other.Bottom + _unit;
            }
            card.Y = Math.Max(0, Math.Min(card.Y, _canvas.Height - card.Height));
            return card;
        }

        private static BitmapSource ToSource(System.Drawing.Bitmap image)
        {
            var data = image.LockBits(new Rectangle(0, 0, image.Width, image.Height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            try
            {
                BitmapSource source = BitmapSource.Create(image.Width, image.Height, 96, 96, PixelFormats.Bgr32, null,
                    data.Scan0, data.Stride * data.Height, data.Stride);
                source.Freeze();
                return source;
            }
            finally
            {
                image.UnlockBits(data);
            }
        }

        private static Brush Frozen(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
