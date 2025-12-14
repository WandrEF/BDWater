using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BDWater
{
    public partial class AddDist : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public AddDist()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверка заполнения полей
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    MessageBox.Show("Введите название района!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox1.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(textBox2.Text))
                {
                    MessageBox.Show("Введите водозабор!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox2.Focus();
                    return;
                }

                string name = textBox1.Text.Trim();
                string point = textBox2.Text.Trim();

                // Проверка длины строк
                if (name.Length > 100)
                {
                    MessageBox.Show("Название района не должно превышать 100 символов!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox1.Focus();
                    return;
                }

                if (point.Length > 100)
                {
                    MessageBox.Show("Водозабор не должен превышать 100 символов!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    textBox2.Focus();
                    return;
                }

                // Добавление в базу данных
                AddDistrictToDatabase(name, point);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении района: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddDistrictToDatabase(string name, string waterIntake)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                // Проверяем, нет ли уже района с таким названием
                if (IsDistrictExists(connection, name))
                {
                    MessageBox.Show("Район с таким названием уже существует!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string query = @"INSERT INTO DISTRICTS (DISTRICT_NAME, WATER_INTAKE) 
                        VALUES (@DistrictName, @WaterIntake)";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@DistrictName", name);
                    command.Parameters.AddWithValue("@WaterIntake", waterIntake);

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Район успешно добавлен!", "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Закрываем форму после успешного добавления
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось добавить район!", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private bool IsDistrictExists(FbConnection connection, string districtName)
        {
            string query = "SELECT COUNT(*) FROM DISTRICTS WHERE DISTRICT_NAME = @DistrictName";

            using (FbCommand command = new FbCommand(query, connection))
            {
                command.Parameters.AddWithValue("@DistrictName", districtName);
                int count = Convert.ToInt32(command.ExecuteScalar());

                return count > 0;
            }
        }
    }
}
