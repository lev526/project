using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using Newtonsoft.Json;
using System.Data.SqlClient;
using System.Data;
namespace School
{
    public partial class MainMenu : Form
    {
        private string role;
        private string connectionString = @"Data Source=VL-3\SQLEXPRESS;Initial Catalog=SchoolD;Integrated Security=True";
        public MainMenu(string userRole)
        {
            InitializeComponent();
            role = userRole;
            this.Load += MainMenu_Load;
            this.FormClosed += (s, e) => Application.Exit();
            SetupUIForRole();
        }
        private void SetupUIForRole()
        {
            dataGridView.MultiSelect = true; // Разрешаем множественный выбор для циклов обработки
            dataGridView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            if (role == "завуч")
            {
                AddButton.Visible = true;
                RemoveButton.Visible = false;
                CorrectButton.Visible = true;
                dataGridView.ReadOnly = false;
                textBoxName.Visible = true;
                textBoxSurname.Visible = true;
                textBoxGrade.Visible = true;
                textBoxClass.Visible = true;
            }
            else if (role == "директор")
            {
                AddButton.Visible = true;
                RemoveButton.Visible = true;
                CorrectButton.Visible = true;
                dataGridView.ReadOnly = false;
                textBoxName.Visible = true;
                textBoxSurname.Visible = true;
                textBoxGrade.Visible = true;
                textBoxClass.Visible = true;
            }
            else if (role == "учитель")
            {
                AddButton.Visible = false;
                RemoveButton.Visible = false;
                CorrectButton.Visible = true;
                dataGridView.ReadOnly = true;
                textBoxName.Visible = false;
                textBoxSurname.Visible = false;
                textBoxGrade.Visible = true;
                textBoxClass.Visible = false;
            }
            else
            {
                AddButton.Visible = false;
                RemoveButton.Visible = false;
                CorrectButton.Visible = false;
                dataGridView.ReadOnly = true;
                textBoxName.Visible = false;
                textBoxSurname.Visible = false;
                textBoxGrade.Visible = false;
                textBoxClass.Visible = false;
            }
        }
        private async void MainMenu_Load(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }
        private async System.Threading.Tasks.Task LoadDataAsync()
        {
            string query = @"
                SELECT s.StudentID, s.Name AS StudentName, s.Surname AS StudentSurname, c.ClassName,
                       t.Name AS TeacherName, t.Surname AS TeacherSurname,
                       g.Subject, g.Score, g.GradeDate
                FROM Students s
                JOIN Classes c ON s.ClassID = c.ClassID
                JOIN Teachers t ON c.TeacherID = t.TeacherID
                LEFT JOIN Grades g ON s.StudentID = g.StudentID";
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        DataTable dt = new DataTable();
                        dt.Load(reader);
                        dataGridView.DataSource = dt;
                    }
                }
            }
        }
        private void dataGridView_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView.CurrentRow != null)
            {
                var row = dataGridView.CurrentRow;
                textBoxName.Text = row.Cells["StudentName"].Value?.ToString() ?? "";
                textBoxSurname.Text = row.Cells["StudentSurname"].Value?.ToString() ?? "";
                textBoxClass.Text = row.Cells["ClassName"].Value?.ToString() ?? "";
                textBoxGrade.Text = row.Cells["Score"].Value?.ToString() ?? "";
            }
        }
        private async void AddButton_Click(object sender, EventArgs e)
        {
            string namesInput = textBoxName.Text.Trim();
            string surnamesInput = textBoxSurname.Text.Trim();
            string className = textBoxClass.Text.Trim();

            if (string.IsNullOrEmpty(namesInput) || string.IsNullOrEmpty(surnamesInput) || string.IsNullOrEmpty(className))
            {
                MessageBox.Show("Пожалуйста, заполните все поля для новых учеников. Введите имена и фамилии через точку с запятой (;).");
                return;
            }

            string[] names = namesInput.Split(';');
            string[] surnames = surnamesInput.Split(';');

            if (names.Length != surnames.Length)
            {
                MessageBox.Show("Количество имен и фамилий должно совпадать.");
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();
                int classID = 0;
                string getClassIDQuery = "SELECT ClassID FROM Classes WHERE ClassName = @ClassName";

                using (SqlCommand cmd = new SqlCommand(getClassIDQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    object result = await cmd.ExecuteScalarAsync();
                    if (result != null)
                        classID = Convert.ToInt32(result);
                    else
                    {
                        MessageBox.Show("Класс не найден");
                        return;
                    }
                }

                string insertStudent = "INSERT INTO Students (Name, Surname, ClassID) VALUES (@Name, @Surname, @ClassID)";
                // Цикл для добавления нескольких студентов
                for (int i = 0; i < names.Length; i++)
                {
                    string name = names[i].Trim();
                    string surname = surnames[i].Trim();
                    if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(surname))
                    {
                        using (SqlCommand cmd = new SqlCommand(insertStudent, conn))
                        {
                            cmd.Parameters.AddWithValue("@Name", name);
                            cmd.Parameters.AddWithValue("@Surname", surname);
                            cmd.Parameters.AddWithValue("@ClassID", classID);
                            await cmd.ExecuteNonQueryAsync();
                        }
                    }
                }
            }
            await LoadDataAsync();
        }
        private async void RemoveButton_Click(object sender, EventArgs e)
        {
            if (dataGridView.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите учеников для удаления");
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();
                // Цикл для удаления выбранных студентов
                foreach (DataGridViewRow row in dataGridView.SelectedRows)
                {
                    if (int.TryParse(row.Cells["StudentID"].Value?.ToString(), out int studentID))
                    {
                        string deleteGrades = "DELETE FROM Grades WHERE StudentID = @StudentID";
                        using (SqlCommand cmd = new SqlCommand(deleteGrades, conn))
                        {
                            cmd.Parameters.AddWithValue("@StudentID", studentID);
                            await cmd.ExecuteNonQueryAsync();
                        }
                        string deleteStudent = "DELETE FROM Students WHERE StudentID = @StudentID";
                        using (SqlCommand cmd = new SqlCommand(deleteStudent, conn))
                        {
                            cmd.Parameters.AddWithValue("@StudentID", studentID);
                            await cmd.ExecuteNonQueryAsync();
                        }
                    }
                }
            }
            await LoadDataAsync();
        }
        private async void CorrectButton_Click(object sender, EventArgs e)
        {
            if (dataGridView.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите учеников для исправления оценки");
                return;
            }

            if (!int.TryParse(textBoxGrade.Text.Trim(), out int score) || score < 1 || score > 5)
            {
                MessageBox.Show("Введите корректную оценку (от 1 до 5)");
                return;
            }

            string subject = "Математика";
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                await conn.OpenAsync();
                foreach (DataGridViewRow row in dataGridView.SelectedRows)
                {
                    if (int.TryParse(row.Cells["StudentID"].Value?.ToString(), out int studentID))
                    {
                        string checkGradeQuery = "SELECT COUNT(*) FROM Grades WHERE StudentID = @StudentID AND Subject = @Subject";
                        int count;
                        using (SqlCommand cmd = new SqlCommand(checkGradeQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@StudentID", studentID);
                            cmd.Parameters.AddWithValue("@Subject", subject);
                            count = (int)await cmd.ExecuteScalarAsync();
                        }
                        if (count > 0)
                        {
                            string updateGrade = "UPDATE Grades SET Score = @Score, GradeDate = GETDATE() WHERE StudentID = @StudentID AND Subject = @Subject";
                            using (SqlCommand cmd = new SqlCommand(updateGrade, conn))
                            {
                                cmd.Parameters.AddWithValue("@Score", score);
                                cmd.Parameters.AddWithValue("@StudentID", studentID);
                                cmd.Parameters.AddWithValue("@Subject", subject);
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }
                        else
                        {
                            string insertGrade = "INSERT INTO Grades (StudentID, Subject, Score, GradeDate) VALUES (@StudentID, @Subject, @Score, GETDATE())";
                            using (SqlCommand cmd = new SqlCommand(insertGrade, conn))
                            {
                                cmd.Parameters.AddWithValue("@StudentID", studentID);
                                cmd.Parameters.AddWithValue("@Subject", subject);
                                cmd.Parameters.AddWithValue("@Score", score);
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }
                    }
                }
            }
            await LoadDataAsync();
        }
    }
}
