using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TASKOS
{
    public partial class FileEditorForm : Form
    {
        private string filePath;
        private string originalContent;
        private bool readOnlyMode;
        private bool loading = true;
        private ProgressBar editorProgress;
        private Label lblEditorStatus;
        public bool WasSaved { get; private set; }

        public FileEditorForm(string path, bool readOnly)
        {
            InitializeComponent();

            filePath = path;
            readOnlyMode = readOnly;
            WasSaved = false;

            // Add a small progress area without changing the Designer file.
            editorProgress = new ProgressBar();
            editorProgress.Minimum = 0;
            editorProgress.Maximum = 100;
            editorProgress.Style = ProgressBarStyle.Continuous;
            editorProgress.Location = new System.Drawing.Point(8, 390);
            editorProgress.Size = new System.Drawing.Size(350, 22);
            editorProgress.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            Controls.Add(editorProgress);

            lblEditorStatus = new Label();
            lblEditorStatus.AutoSize = true;
            lblEditorStatus.Location = new System.Drawing.Point(365, 394);
            lblEditorStatus.Text = "Preparing...";
            lblEditorStatus.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            Controls.Add(lblEditorStatus);

            btnSave.Enabled = !readOnly;
            btnSave.Visible = !readOnly;
            rtbContent.ReadOnly = readOnly;
            Text = readOnly ? "Read File" : "Write File";

            Shown += FileEditorForm_Shown;
        }

        private async void FileEditorForm_Shown(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    MessageBox.Show("File does not exist!");
                    Close();
                    return;
                }

                lblEditorStatus.Text = "Reading file...";
                editorProgress.Style = ProgressBarStyle.Continuous;
                editorProgress.Value = 0;
                var readProgress = new Progress<int>(value =>
                {
                    editorProgress.Value = Math.Max(0, Math.Min(100, value));
                });

                originalContent = await Task.Run(() => ReadFileInBackground(filePath, readProgress));

                rtbContent.Text = originalContent;
                rtbContent.ReadOnly = readOnlyMode;
                loading = false;

                editorProgress.Style = ProgressBarStyle.Continuous;
                editorProgress.Value = 100;
                lblEditorStatus.Text = "File loaded successfully.";
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Access denied to this file!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Read Error: " + ex.Message);
                Close();
            }
        }

        private string ReadFileInBackground(string path, IProgress<int> progress)
        {
            StringBuilder content = new StringBuilder();
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                long totalBytes = stream.Length;
                char[] buffer = new char[8192];
                int read;
                while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    content.Append(buffer, 0, read);
                    int percent = totalBytes == 0 ? 100 : (int)(stream.Position * 100 / totalBytes);
                    progress.Report(Math.Max(0, Math.Min(100, percent)));
                }
            }
            progress.Report(100);
            return content.ToString();
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            if (loading)
                return;

            try
            {
                string newContent = rtbContent.Text;
                if (newContent == originalContent)
                {
                    MessageBox.Show("No changes were made!");
                    return;
                }

                btnSave.Enabled = false;
                rtbContent.Enabled = false;
                editorProgress.Value = 0;
                editorProgress.Style = ProgressBarStyle.Continuous;
                lblEditorStatus.Text = "Saving file...";
                var writeProgress = new Progress<int>(value =>
                {
                    editorProgress.Value = Math.Max(0, Math.Min(100, value));
                });

                await Task.Run(() => WriteFileInBackground(filePath, newContent, writeProgress));

                originalContent = newContent;
                WasSaved = true;
                editorProgress.Style = ProgressBarStyle.Continuous;
                editorProgress.Value = 100;
                lblEditorStatus.Text = "File saved successfully.";

                MessageBox.Show("File saved successfully!");
                Close();
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("You don't have permission to save this file!");
                btnSave.Enabled = true;
                rtbContent.Enabled = true;
                editorProgress.Style = ProgressBarStyle.Continuous;
                lblEditorStatus.Text = "Save failed.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save Error: " + ex.Message);
                btnSave.Enabled = true;
                rtbContent.Enabled = true;
                editorProgress.Style = ProgressBarStyle.Continuous;
                lblEditorStatus.Text = "Save failed.";
            }
        }

        private void WriteFileInBackground(string path, string content, IProgress<int> progress)
        {
            using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                const int chunkSize = 8192;
                int written = 0;
                while (written < content.Length)
                {
                    int count = Math.Min(chunkSize, content.Length - written);
                    writer.Write(content.Substring(written, count));
                    written += count;
                    int percent = content.Length == 0 ? 100 : (int)(written * 100L / content.Length);
                    progress.Report(percent);
                }
                writer.Flush();
            }
            progress.Report(100);
        }

        private void Form2_Load(object sender, EventArgs e)
        {
        }

        private void rtbContent_TextChanged(object sender, EventArgs e)
        {
        }
    }
}
