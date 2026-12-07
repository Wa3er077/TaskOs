using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TASKOS
{
    public partial class MainForm : Form
    {
        private int testCounter = 0;
        private readonly object counterLock = new object();
        private int operationsCount = 0;
        private readonly object LogLock = new object();

        private readonly Stack<string> previousPaths = new Stack<string>();
        private Button btnBack;
        private bool operationRunning = false;

        public MainForm()
        {
            InitializeComponent();

            // Events for these controls are already connected in MainForm.Designer.cs.
            backgroundWorker1.RunWorkerCompleted += Worker_RunWorkerCompleted;

            dgvFiles.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvFiles.MultiSelect = false;
            dgvFiles.ReadOnly = true;
            dgvFiles.AllowUserToAddRows = false;

            lblStatus.Text = "Ready...";
            lblOperationCount.Text = "Operations Count: 0";
            progressOperation.Minimum = 0;
            progressOperation.Maximum = 100;
            progressOperation.Value = 0;

            // Create Back button
            btnBack = new Button();
            btnBack.Name = "btnBack";
            btnBack.Text = "← Back";

            btnBack.Location = new System.Drawing.Point(700, 10);
            btnBack.Size = new System.Drawing.Size(85, 32);

            btnBack.BackColor = System.Drawing.Color.White;
            btnBack.ForeColor = System.Drawing.Color.Black;

            btnBack.Enabled = false;
            btnBack.Click += btnBack_Click;

            // Add button inside the blue header
            pnlHeader.Controls.Add(btnBack);
            btnBack.BringToFront();

            dgvFiles.CellDoubleClick += dgvFiles_CellDoubleClick;
        }

        private string AskForName(string title, string message)
        {
            using (Form prompt = new Form())
            {
                prompt.Width = 400;
                prompt.Height = 160;
                prompt.Text = title;
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;

                Label lbl = new Label();
                lbl.Text = message;
                lbl.Left = 10;
                lbl.Top = 15;
                lbl.AutoSize = true;

                TextBox txt = new TextBox();
                txt.Left = 10;
                txt.Top = 45;
                txt.Width = 360;

                Button btnOK = new Button();
                btnOK.Text = "OK";
                btnOK.Left = 190;
                btnOK.Top = 80;
                btnOK.DialogResult = DialogResult.OK;

                Button btnCancel = new Button();
                btnCancel.Text = "Cancel";
                btnCancel.Left = 280;
                btnCancel.Top = 80;
                btnCancel.DialogResult = DialogResult.Cancel;

                prompt.Controls.Add(lbl);
                prompt.Controls.Add(txt);
                prompt.Controls.Add(btnOK);
                prompt.Controls.Add(btnCancel);
                prompt.AcceptButton = btnOK;
                prompt.CancelButton = btnCancel;

                if (prompt.ShowDialog(this) == DialogResult.OK)
                    return txt.Text.Trim();

                return null;
            }
        }

        private bool ValidName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                   name == Path.GetFileName(name) &&
                   name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        private void SetBusy(bool busy, string status)
        {
            operationRunning = busy;
            btnBrowse.Enabled = !busy;
            btnBack.Enabled = !busy && previousPaths.Count > 0;
            btnCreateFile.Enabled = !busy;
            btnCreateFolder.Enabled = !busy;
            btnDelete.Enabled = !busy;
            btnCopy.Enabled = !busy;
            btnMove.Enabled = !busy;
            btnRead.Enabled = !busy;
            btnWrite.Enabled = !busy;
            btnSearch.Enabled = !busy;
            btnTestsync.Enabled = !busy;
            dgvFiles.Enabled = !busy;
            lblStatus.Text = status;
        }

        private void StartProgress(string status)
        {
            progressOperation.Style = ProgressBarStyle.Continuous;
            progressOperation.Minimum = 0;
            progressOperation.Maximum = 100;
            progressOperation.Value = 0;
            SetBusy(true, status);
        }

        private void FinishProgress(string status)
        {
            progressOperation.Style = ProgressBarStyle.Continuous;
            progressOperation.Minimum = 0;
            progressOperation.Maximum = 100;
            progressOperation.Value = 100;
            SetBusy(false, status);
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            if (operationRunning)
                return;

            string currentPath = txtPath.Text;
            DirectoryInfo parent = Directory.GetParent(currentPath);

            if (parent != null)
            {
                LoadFiles(parent.FullName, false);
            }

            UpdateBackButton();
        }

        private void dgvFiles_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (operationRunning || e.RowIndex < 0)
                return;

            string selectedPath = Convert.ToString(dgvFiles.Rows[e.RowIndex].Tag);

            if (!string.IsNullOrEmpty(selectedPath) && Directory.Exists(selectedPath))
            {
                LoadFiles(selectedPath, false);
                UpdateBackButton();
            }
        }
        private void UpdateBackButton()
        {
            DirectoryInfo parent = Directory.GetParent(txtPath.Text);

            btnBack.Enabled = parent != null;
        }

        private void button7_Click(object sender, EventArgs e)
        {
            MoveSelectedFile();
        }

        private async void MoveSelectedFile()
        {
            if (dgvFiles.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a file first!");
                return;
            }

            string sourcePath = Convert.ToString(dgvFiles.SelectedRows[0].Tag);
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                MessageBox.Show("Please select a file, not a folder.");
                return;
            }

            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select destination folder";
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                string destinationPath = Path.Combine(dialog.SelectedPath, Path.GetFileName(sourcePath));
                if (File.Exists(destinationPath) || Directory.Exists(destinationPath))
                {
                    MessageBox.Show("A file or folder with this name already exists in the destination.");
                    return;
                }

                try
                {
                    StartProgress("Moving file...");
                    progressOperation.Style = ProgressBarStyle.Marquee;

                    await Task.Run(() => File.Move(sourcePath, destinationPath));

                    FinishProgress("File moved successfully.");
                    LogOperation("Moved File: " + Path.GetFileName(sourcePath));
                    LoadFiles(txtPath.Text, false);
                    MessageBox.Show("File moved successfully!");
                }
                catch (Exception ex)
                {
                    FinishProgress("Move failed.");
                    MessageBox.Show("Move Error: " + ex.Message);
                }
            }
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            if (operationRunning)
                return;

            using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
            {
                if (folderDialog.ShowDialog() == DialogResult.OK)
                {
                    string selectedPath = folderDialog.SelectedPath;

                    if (Directory.Exists(selectedPath))
                    {
                        LoadFiles(selectedPath, false);
                        UpdateBackButton();

                        LogOperation("Folder selected: " + selectedPath);
                    }
                    else
                    {
                        MessageBox.Show("Selected folder does not exist!", "Invalid Path",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            if (Directory.Exists(txtPath.Text))
                LoadFiles(txtPath.Text, false);
        }

        private async void btnCreateFile_Click(object sender, EventArgs e)
        {
            try
            {
                string path = txtPath.Text;
                if (!Directory.Exists(path))
                {
                    MessageBox.Show("Please select a valid folder.");
                    return;
                }

                string name = AskForName("Create File", "Enter file name:");
                if (string.IsNullOrWhiteSpace(name))
                    return;
                if (!ValidName(name))
                {
                    MessageBox.Show("Invalid file name.");
                    return;
                }

                string filePath = Path.Combine(path, name);
                if (File.Exists(filePath) || Directory.Exists(filePath))
                {
                    MessageBox.Show("This name already exists.");
                    return;
                }

                await Task.Run(() =>
                {
                    using (FileStream stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write))
                    {
                    }
                });

                LogOperation("File created: " + name);
                LoadFiles(path, false);
                lblStatus.Text = "File Created Successfully";
                MessageBox.Show("File created successfully!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnWrite_Click(object sender, EventArgs e)
        {
            OpenSelectedFile(false);
        }

        private void btnRead_Click(object sender, EventArgs e)
        {
            OpenSelectedFile(true);
        }

        private void OpenSelectedFile(bool readOnly)
        {
            if (dgvFiles.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a file first!");
                return;
            }

            string path = Convert.ToString(dgvFiles.SelectedRows[0].Tag);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                MessageBox.Show("File not found. Please select a file, not a folder.");
                return;
            }

            using (FileEditorForm form = new FileEditorForm(path, readOnly))
            {
                form.ShowDialog(this);
                if (form.WasSaved)
                {
                    LogOperation("Write File: " + Path.GetFileName(path));
                    LoadFiles(txtPath.Text, false);
                }
                else if (readOnly)
                {
                    LogOperation("Read File: " + Path.GetFileName(path));
                }
            }
        }

        private async void btnCreateFolder_Click(object sender, EventArgs e)
        {
            try
            {
                string path = txtPath.Text;
                if (!Directory.Exists(path))
                {
                    MessageBox.Show("Please select a valid folder.");
                    return;
                }

                string name = AskForName("Create Folder", "Enter folder name:");
                if (string.IsNullOrWhiteSpace(name))
                    return;
                if (!ValidName(name))
                {
                    MessageBox.Show("Invalid folder name.");
                    return;
                }

                string folderPath = Path.Combine(path, name);
                if (Directory.Exists(folderPath) || File.Exists(folderPath))
                {
                    MessageBox.Show("This name already exists.");
                    return;
                }

                await Task.Run(() => Directory.CreateDirectory(folderPath));
                LogOperation("Folder created: " + name);
                LoadFiles(path, false);
                lblStatus.Text = "Folder Created Successfully";
                MessageBox.Show("Folder created successfully!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void LogOperation(string message)
        {
            if (IsDisposed || Disposing)
                return;

            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(() => LogOperation(message)));
                }
                catch (InvalidOperationException)
                {
                }
                return;
            }

            lock (LogLock)
            {
                rtbLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " +
                    message + Environment.NewLine);
                operationsCount++;
                lblOperationCount.Text = "Operations Count: " + operationsCount;
            }
        }

        private async void btnCopy_Click(object sender, EventArgs e)
        {
            if (dgvFiles.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a file first!");
                return;
            }

            string sourcePath = Convert.ToString(dgvFiles.SelectedRows[0].Tag);
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                MessageBox.Show("Please select a file, not a folder.");
                return;
            }

            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select destination folder";
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                string destinationPath = Path.Combine(dialog.SelectedPath, Path.GetFileName(sourcePath));
                if (File.Exists(destinationPath) || Directory.Exists(destinationPath))
                {
                    MessageBox.Show("A file or folder with this name already exists in the destination.");
                    return;
                }

                try
                {
                    StartProgress("Copying file...");
                    var progress = new Progress<int>(value =>
                    {
                        if (!IsDisposed)
                            progressOperation.Value = Math.Max(0, Math.Min(100, value));
                    });

                    await CopyFileWithProgressAsync(sourcePath, destinationPath, progress);
                    FinishProgress("File copied successfully.");
                    LogOperation("Copied File: " + Path.GetFileName(sourcePath));
                    MessageBox.Show("File copied successfully!");
                }
                catch (Exception ex)
                {
                    FinishProgress("Copy failed.");
                    MessageBox.Show("Copy Error: " + ex.Message);
                }
            }
        }

        private async Task CopyFileWithProgressAsync(string source, string destination, IProgress<int> progress)
        {
            await Task.Run(() =>
            {
                const int bufferSize = 1024 * 1024;
                byte[] buffer = new byte[bufferSize];
                long total = new FileInfo(source).Length;
                long copied = 0;

                try
                {
                    using (FileStream input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        int read;
                        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            output.Write(buffer, 0, read);
                            copied += read;
                            int percent = total == 0 ? 100 : (int)(copied * 100 / total);
                            progress.Report(percent);
                        }
                    }
                }
                catch
                {
                    if (File.Exists(destination))
                    {
                        try { File.Delete(destination); } catch { }
                    }
                    throw;
                }
            });
        }

        private async void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgvFiles.SelectedRows.Count == 0)
                {
                    MessageBox.Show("Please select a file or folder.");
                    return;
                }

                string selectedPath = Convert.ToString(dgvFiles.SelectedRows[0].Tag);
                string name = Path.GetFileName(selectedPath);

                DialogResult result = MessageBox.Show(
                    "Are you sure you want to delete " + name + "?\n" +
                    "If it is a folder, all its contents will be deleted.",
                    "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result != DialogResult.Yes)
                    return;

                await Task.Run(() =>
                {
                    if (File.Exists(selectedPath))
                        File.Delete(selectedPath);
                    else if (Directory.Exists(selectedPath))
                        Directory.Delete(selectedPath, true);
                    else
                        throw new FileNotFoundException("File or folder no longer exists.");
                });

                LogOperation("Deleted: " + name);
                LoadFiles(txtPath.Text, false);
                lblStatus.Text = "Deleted Successfully";
                MessageBox.Show("Deleted successfully!");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearchName.Text) ||
                txtSearchName.Text == "Write File Name:")
            {
                MessageBox.Show("Enter file name first!");
                return;
            }

            if (!Directory.Exists(txtPath.Text))
            {
                MessageBox.Show("Please select a valid folder first.");
                return;
            }

            if (backgroundWorker1.IsBusy)
            {
                MessageBox.Show("Search is already running!");
                return;
            }

            SetBusy(true, "Searching...");
            progressOperation.Style = ProgressBarStyle.Marquee;
            backgroundWorker1.RunWorkerAsync(Path.Combine(txtPath.Text, txtSearchName.Text.Trim()));
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            lock (LogLock)
            {
                rtbLog.Clear();
            }
        }

        private string FormatSize(long bytes)
        {
            if (bytes < 1024)
                return bytes + " B";
            if (bytes < 1024 * 1024)
                return (bytes / 1024.0).ToString("0.00") + " KB";
            if (bytes < 1024L * 1024 * 1024)
                return (bytes / (1024.0 * 1024)).ToString("0.00") + " MB";
            return (bytes / (1024.0 * 1024 * 1024)).ToString("0.00") + " GB";
        }

        private void LoadFiles(string path, bool rememberCurrent)
        {
            try
            {
                if (!Directory.Exists(path))
                    throw new DirectoryNotFoundException("Folder does not exist.");

                dgvFiles.Rows.Clear();
                string[] directories = Directory.GetDirectories(path);
                foreach (string dir in directories)
                {
                    DirectoryInfo info = new DirectoryInfo(dir);
                    int index = dgvFiles.Rows.Add(info.Name, "Folder", "-", info.LastWriteTime.ToString());
                    dgvFiles.Rows[index].Tag = dir;
                }

                string[] files = Directory.GetFiles(path);
                foreach (string file in files)
                {
                    FileInfo info = new FileInfo(file);
                    int index = dgvFiles.Rows.Add(info.Name, info.Extension, FormatSize(info.Length),
                        info.LastWriteTime.ToString());
                    dgvFiles.Rows[index].Tag = file;
                }

                txtPath.Text = path;
                UpdateDriveInfo(path);
                lblStatus.Text = "Files Loaded Successfully";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "File Manager",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateDriveInfo(string path)
        {
            try
            {
                string root = Path.GetPathRoot(Path.GetFullPath(path));
                DriveInfo drive = new DriveInfo(root);
                lblDriveName.Text = "Drive: " + drive.Name;
                lblDriveTotal.Text = "Total: " + FormatSize(drive.TotalSize);
                lblDriveFree.Text = "Free: " + FormatSize(drive.AvailableFreeSpace);
            }
            catch
            {
                lblDriveName.Text = "Drive: N/A";
                lblDriveTotal.Text = "Total: N/A";
                lblDriveFree.Text = "Free: N/A";
            }
        }

        private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
        {
            string searchPath = Convert.ToString(e.Argument);
            string directory = Path.GetDirectoryName(searchPath);
            string fileName = Path.GetFileName(searchPath);
            e.Result = Directory.GetFiles(directory, fileName, SearchOption.AllDirectories);
        }

        private void Worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            progressOperation.Style = ProgressBarStyle.Continuous;
            progressOperation.Value = 0;
            SetBusy(false, "Search completed.");

            if (e.Error != null)
            {
                MessageBox.Show("Search Error: " + e.Error.Message);
                return;
            }

            if (e.Cancelled)
            {
                lblStatus.Text = "Search cancelled.";
                return;
            }

            string[] results = (string[])e.Result;
            StringBuilder message = new StringBuilder();
            message.AppendLine("Found " + results.Length + " matching file(s).");

            int shown = Math.Min(results.Length, 15);
            for (int i = 0; i < shown; i++)
                message.AppendLine(results[i]);

            if (results.Length > shown)
                message.AppendLine("...and " + (results.Length - shown) + " more.");

            MessageBox.Show(message.ToString(), "Search Results");
            LogOperation("Search completed. Found " + results.Length + " file(s).");
        }

        private void TestSynchronization()
        {
            if (operationRunning)
                return;

            testCounter = 0;
            progressOperation.Style = ProgressBarStyle.Continuous;
            progressOperation.Minimum = 0;
            progressOperation.Maximum = 5000;
            progressOperation.Value = 0;
            SetBusy(true, "Running synchronization test...");

            Task[] tasks = new Task[5];
            for (int i = 0; i < tasks.Length; i++)
            {
                tasks[i] = Task.Run(() =>
                {
                    for (int j = 0; j < 1000; j++)
                    {
                        int current;
                        lock (counterLock)
                        {
                            testCounter++;
                            current = testCounter;
                        }

                        if (current % 50 == 0)
                        {
                            BeginInvoke(new Action(() =>
                            {
                                if (!IsDisposed && current > progressOperation.Value)
                                    progressOperation.Value = Math.Min(current, progressOperation.Maximum);
                            }));
                        }
                    }
                });
            }

            Task.WhenAll(tasks).ContinueWith(t =>
            {
                BeginInvoke(new Action(() =>
                {
                    SetBusy(false, t.IsFaulted ? "Synchronization test failed." : "Synchronization test completed.");
                    if (t.IsFaulted)
                    {
                        MessageBox.Show(t.Exception.GetBaseException().Message);
                        return;
                    }

                    progressOperation.Value = 5000;
                    LogOperation("Synchronization Test Completed: " + testCounter);
                    MessageBox.Show("Synchronization test completed.\nFinal counter: " + testCounter);
                }));
            });
        }

        private void btnTestsync_Click_1(object sender, EventArgs e)
        {
            TestSynchronization();
        }

        // Empty Designer event handlers are kept because the Designer file references them.
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
        private void lblOperationCount_Click(object sender, EventArgs e) { }
        private void lblDriveName_Click(object sender, EventArgs e) { }
        private void grpDriveInfo_Enter(object sender, EventArgs e) { }
        private void rtbLog_TextChanged(object sender, EventArgs e) { }
        private void grpLog_Enter(object sender, EventArgs e) { }
        private void progressOperation_Click(object sender, EventArgs e) { }
        private void txtPath_TextChanged(object sender, EventArgs e) { }
        private void lblStatus_Click(object sender, EventArgs e) { }
    }
}
