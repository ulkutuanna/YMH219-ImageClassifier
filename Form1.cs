namespace YMH219_ImageClassifier
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private async void btnEgit_Click(object sender, EventArgs e)
        {
            using var klasorDialog = new FolderBrowserDialog
            {
                Description = "Kedi ve Kopek klasörlerini içeren veri seti klasörünü seçin"
            };
            if (klasorDialog.ShowDialog() != DialogResult.OK) return;

            using var kayitDialog = new SaveFileDialog
            {
                Filter = "Model dosyası|*.zip",
                FileName = "model.zip",
                Title = "Modelin kaydedileceği yeri seçin"
            };
            if (kayitDialog.ShowDialog() != DialogResult.OK) return;

            btnEgit.Enabled = false;
            lblSonuc.Text = "Eğitim sürüyor, lütfen bekleyin...";
            try
            {
                var trainer = new ModelTrainer();
                string rapor = await Task.Run(() =>
                    trainer.Train(klasorDialog.SelectedPath, kayitDialog.FileName));
                lblSonuc.Text = rapor;
            }
            catch (Exception ex)
            {
                lblSonuc.Text = "Eğitim başarısız.";
                MessageBox.Show("Eğitim sırasında hata: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnEgit.Enabled = true;
            }
        }
    }
}
