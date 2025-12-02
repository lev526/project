using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.IO;
using Newtonsoft.Json;
using System.Net.Http;
using System.Threading.Tasks;
namespace School
{
    public partial class Form2 : Form
    {
        public class User
        {
            public string Login { get; set; }
            public string Password { get; set; }
            public string Role { get; set; }
        }
        private string usersFilePath = "users.json";
        public static List<User> Users = new List<User>();
        private static readonly HttpClient httpClient = new HttpClient();
        private void LoadUsers()
        {
            if (File.Exists(usersFilePath))
            {
                try
                {
                    string json = File.ReadAllText(usersFilePath);
                    var loadedUsers = JsonConvert.DeserializeObject<List<User>>(json);
                    if (loadedUsers != null)
                        Users = loadedUsers;
                }
                catch
                {
                    MessageBox.Show("Ошибка загрузки данных пользователей");
                    Users = new List<User>();
                }
            }
            else
            {
                Users = new List<User>();
            }
        }
        private void SaveUsers()
        {
            try
            {
                string json = JsonConvert.SerializeObject(Users, Formatting.Indented);
                File.WriteAllText(usersFilePath, json);
            }
            catch
            {
                MessageBox.Show("Ошибка при сохранении данных");
            }
        }
        public Form2()
        {
            InitializeComponent();
            ButtonLogin.Click += ButtonLogin_Click;
            ButtonRegister.Click += ButtonRegister_Click;
            GenLogButton.Click += async (s, e) => await GenerateRandomLoginAsync();
            GenPassButton.Click += async (s, e) => await GenerateRandomPasswordAsync();
            this.Load += Form2_Load;
        }
        private void Form2_Load(object sender, EventArgs e)
        {
            LoadUsers();
        }
        private async Task GenerateRandomLoginAsync()
        {
            try
            {
                var response = await httpClient.GetAsync("https://randomuser.me/api/");
                response.EnsureSuccessStatusCode();
                string jsonResponse = await response.Content.ReadAsStringAsync();
                dynamic data = JsonConvert.DeserializeObject(jsonResponse);
                string login = data.results[0].login.username;
                textBoxRegLogin.Text = login;
            }
            catch
            {
                MessageBox.Show("Ошибка при генерации логина. Попробуйте вручную.");
            }
        }
        private async Task GenerateRandomPasswordAsync()
        {
            try
            {
                var response = await httpClient.GetAsync("https://randomuser.me/api/");
                response.EnsureSuccessStatusCode();
                string jsonResponse = await response.Content.ReadAsStringAsync();
                dynamic data = JsonConvert.DeserializeObject(jsonResponse);
                string password = data.results[0].login.password;
                textBoxRegPassword.Text = password;
            }
            catch
            {
                MessageBox.Show("Ошибка при генерации пароля. Попробуйте вручную.");
            }
        }
        private void ButtonLogin_Click(object sender, EventArgs e)
        {
            string login = textBoxLogin.Text.Trim();
            string password = textBoxPassword.Text.Trim();
            var user = Users.Find(u => u.Login == login && u.Password == password);
            if (user != null)
            {
                string role = user.Role;
                MainMenu mainForm = new MainMenu(role);
                mainForm.Show();
                this.Hide();
            }
            else
            {
                MessageBox.Show("Неверный логин или пароль.");
            }
        }
        private void ButtonRegister_Click(object sender, EventArgs e)
        {
            string login = textBoxRegLogin.Text.Trim();
            string password = textBoxRegPassword.Text.Trim();
            string role = listBoxRole.SelectedItem as string;
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(role))
            {
                MessageBox.Show("Заполните все поля для регистрации и выберите роль");
                return;
            }
            if (Users.Exists(u => u.Login == login))
            {
                MessageBox.Show("Этот логин уже зарегистрирован");
                return;
            }
            Users.Add(new User { Login = login, Password = password, Role = role });
            SaveUsers();
            MessageBox.Show("Регистрация прошла успешно");
        }
    }
}