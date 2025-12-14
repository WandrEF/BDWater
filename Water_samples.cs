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
    public partial class Water_samples : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public Water_samples()
        {
            InitializeComponent();
        }

        private void Water_samples_Load(object sender, EventArgs e)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
SELECT 
    SAMPLE_ID as SampleID,
    LOCATION_DESCRIPTION as LocationDescription
FROM WATER_SAMPLES 
ORDER BY SAMPLE_DATE DESC, SAMPLE_TIME DESC";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        using (FbDataAdapter adapter = new FbDataAdapter(command))
                        {
                            DataTable dataTable = new DataTable();
                            adapter.Fill(dataTable);

                            // Очистка существующих строк
                            dataGridView1.Rows.Clear();

                            foreach (DataRow row in dataTable.Rows)
                            {
                                int rowIndex = dataGridView1.Rows.Add();
                                dataGridView1.Rows[rowIndex].Cells["Column1"].Value = row["SampleID"];              // ID пробы
                                dataGridView1.Rows[rowIndex].Cells["Column2"].Value = row["LocationDescription"];  // Описание локации
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных проб воды: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Проверяем, что кликнули не по заголовку
            if (e.RowIndex < 0) return;

            try
            {
                // Получаем ID записи из выделенной строки
                if (dataGridView1.Rows[e.RowIndex].Cells["Column1"].Value != null)
                {
                    int sampleId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["Column1"].Value);
                    LoadSampleDetails(sampleId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSampleDetails(int sampleId)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                // Исправленный запрос - убраны комментарии и лишние пробелы
                string query = @"SELECT 
                        ws.SAMPLE_DATE, 
                        ws.SAMPLE_TIME, 
                        ws.LOCATION_DESCRIPTION,
                        ws.SAMPLE_IMAGE,
                        d.DISTRICT_NAME
                    FROM WATER_SAMPLES ws
                    INNER JOIN DISTRICTS d ON ws.DISTRICT_ID = d.DISTRICT_ID
                    WHERE ws.SAMPLE_ID = @SampleId";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@SampleId", sampleId);

                    using (FbDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            // Заполняем текстовые поля данными из базы
                            textBox1.Text = reader["DISTRICT_NAME"].ToString();

                            // Преобразуем DATE в строку
                            if (reader["SAMPLE_DATE"] != DBNull.Value)
                            {
                                DateTime sampleDate = (DateTime)reader["SAMPLE_DATE"];
                                textBox2.Text = sampleDate.ToString("dd.MM.yyyy");
                            }

                            // Преобразуем TIME в строку
                            if (reader["SAMPLE_TIME"] != DBNull.Value)
                            {
                                TimeSpan sampleTime = (TimeSpan)reader["SAMPLE_TIME"];
                                textBox3.Text = sampleTime.ToString(@"hh\:mm\:ss");
                            }

                            // Описание местоположения
                            textBox4.Text = reader["LOCATION_DESCRIPTION"] != DBNull.Value ?
                                          reader["LOCATION_DESCRIPTION"].ToString() : "";

                            // Загружаем изображение в PictureBox
                            LoadImageToPictureBox(reader["SAMPLE_IMAGE"]);
                        }
                        else
                        {
                            MessageBox.Show("Запись не найдена!", "Информация",
                                          MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
            }
        }

        private void LoadImageToPictureBox(object imageData)
        {
            try
            {
                if (imageData != DBNull.Value && imageData != null)
                {
                    // Преобразуем BLOB данные в массив байтов
                    byte[] imageBytes = (byte[])imageData;

                    using (MemoryStream ms = new MemoryStream(imageBytes))
                    {
                        Image image = Image.FromStream(ms);
                        pictureBox1.Image = image;

                        // Настраиваем отображение изображения
                        pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
                    }
                }
                else
                {
                    // Если изображения нет, очищаем PictureBox
                    pictureBox1.Image = null;
                    pictureBox1.SizeMode = PictureBoxSizeMode.Normal;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке изображения: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                pictureBox1.Image = null;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            wat_samAdd wtt = new wat_samAdd();
            wtt.ShowDialog(this);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверяем, что есть выделенная строка в DataGridView
                if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Выберите запись для редактирования!", "Информация",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Получаем ID записи из выделенной строки
                if (dataGridView1.CurrentRow.Cells["Column1"].Value == null)
                {
                    MessageBox.Show("Не удалось получить ID записи!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int sampleId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["Column1"].Value);

                // Создаем и показываем форму редактирования
                wat_samRed wttw = new wat_samRed();

                // Передаем данные в форму редактирования
                wttw.SetSampleData(sampleId);

                // Показываем форму как диалог
                DialogResult result = wttw.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии формы редактирования: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
