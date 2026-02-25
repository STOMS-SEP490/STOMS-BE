-- =========================================================
-- FSTEM - Sample Data Insert Script
-- Hệ thống quản lý vận hành và giảng dạy STEM cấp 3
-- =========================================================

-- =========================
-- A) ROLES
-- =========================
INSERT INTO roles (role_name) VALUES
  ('manager'),
  ('team leader'),
  ('program coordinator'),
  ('teacher'),
  ('ta');


-- =========================
-- B) USERS
-- =========================
INSERT INTO users (email, password_hash, is_active, role_id) VALUES
  ('manager@fpt.edu.vn',     '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',   true,  1),
  ('teamleader@fpt.edu.vn','$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',    true,  2),
  ('pc1@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',   true,  3),
  ('teacher1@fpt.edu.vn',  '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',      true,  4),
  ('hauhnse183392@fpt.edu.vn','$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',      true,  4),
  ('teacher3@fpt.edu.vn','$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',     true,  4),
  ('ta1@fpt.edu.vn',       '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',     true,  5),
  ('ta2@fpt.edu.vn',       '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',     true,  5),
  ('ta3@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',     true,  5),
  ('ta4@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',   true,  5),
  ('pc2@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe',  true,  3),
  ('accban@fpt.edu.vn', '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', false, 4);  -- tài khoản đã vô hiệu hóa


-- =========================
-- C) TEAMS
-- =========================
INSERT INTO teams (team_name) VALUES
  ('Team Robot & Automation'),
  ('Team AI & Machine Learning'),
  ('Team IoT & Electronics'),
  ('Team Operations');


-- =========================
-- D) MEMBERS (gắn với users)
-- =========================
INSERT INTO members (user_id, team_id, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  (1,  4, 'Huỳnh Quản Lý',    '0333006947', '123 Lê Lợi, Q1, TP.HCM',          '05560772701', 'TPB',  'TP Bank',    NULL),
  (2,  4, 'Nguyễn Văn Minh',    '0901234567', '123 Lê Lợi, Q1, TP.HCM',          '079201001234', 'VCB',  'Vietcombank',    NULL),
  (3,  4, 'Trần Thị Lan',       '0912345678', '45 Nguyễn Huệ, Q1, TP.HCM',        '079201005678', 'TCB',  'Techcombank',    NULL),
  (4,  1, 'Lê Hoàng Nam',       '0923456789', '78 Cách Mạng Tháng 8, Q3, TP.HCM', '079201009012', 'VCB',  'Vietcombank',    '8201234567'),
  (5,  1, 'Phạm Thị Thu',       '0934567890', '22 Đinh Tiên Hoàng, BT, TP.HCM',   '079201003456', 'ACB',  'ACB',            '8201234568'),
  (6,  2, 'Hoàng Minh Khoa',    '0945678901', '99 Hoàng Diệu, Q4, TP.HCM',        '079201007890', 'MB',   'MB Bank',        '8201234569'),
  (7,  1, 'Vũ Thanh Tùng',      '0956789012', '67 Trường Chinh, Tân Bình, TP.HCM','079201002345', 'VCB',  'Vietcombank',    NULL),
  (8,  2, 'Đỗ Thị Hương',       '0967890123', '34 Lý Thường Kiệt, Q10, TP.HCM',   '079201006789', 'BIDV', 'BIDV',           NULL),
  (9,  3, 'Bùi Quang Hải',      '0978901234', '56 Phan Xích Long, PN, TP.HCM',    '079201001111', 'TCB',  'Techcombank',    NULL),
  (10, 4, 'Đặng Thị Cẩm',       '0989012345', '11 Võ Văn Tần, Q3, TP.HCM',        '079201002222', 'ACB',  'ACB',            NULL),
  (11, 4, 'Trịnh Văn Đức',      '0990123456', '88 Bà Huyện Thanh Quan, Q3, TP.HCM','079201003333','VCB',  'Vietcombank',    NULL),
  (12, 3, 'Cao Thị Bích Ngọc',  '0901122334', '15 Sư Vạn Hạnh, Q10, TP.HCM',     '079201004444', 'MB',   'MB Bank',        '8201234570');

-- Gán leader cho từng team
UPDATE teams SET leader_member_id = 1 WHERE team_id = 4; -- Nguyễn Văn Minh
UPDATE teams SET leader_member_id = 3 WHERE team_id = 1; -- Lê Hoàng Nam
UPDATE teams SET leader_member_id = 5 WHERE team_id = 2; -- Hoàng Minh Khoa
UPDATE teams SET leader_member_id = 8 WHERE team_id = 3; -- Bùi Quang Hải


-- =========================
-- E) TOPICS
-- =========================
INSERT INTO topics (topic_name, description, is_active) VALUES
  ('Lập trình Robot',       'Các kỹ năng lập trình và điều khiển robot tự động hóa',               true),
  ('Trí tuệ nhân tạo',      'Ứng dụng AI và Machine Learning trong các bài toán thực tế',           true),
  ('Internet of Things',    'Kết nối thiết bị thông minh, cảm biến và hệ thống nhúng',             true),
  ('Drone & UAV',           'Thiết kế, lập trình và vận hành máy bay không người lái',             true),
  ('In 3D & Thiết kế',      'Thiết kế mô hình 3D và in ấn sản phẩm bằng máy in 3D',               true),
  ('Điện tử cơ bản',        'Nguyên lý điện tử, mạch điện và linh kiện cơ bản',                   true),
  ('Toán học ứng dụng',     'Toán học trong khoa học kỹ thuật: đại số tuyến tính, xác suất',       true),
  ('Tư duy sáng tạo STEM',  'Kỹ năng tư duy phản biện và giải quyết vấn đề theo hướng STEM',      true),
  ('Cánh tay Robot',        'Lập trình và điều khiển cánh tay robot công nghiệp và giáo dục',      true),
  ('Xử lý hình ảnh',        'Computer Vision và xử lý ảnh ứng dụng trong robot và AI',            true);


-- =========================
-- F) SKILLS
-- =========================
INSERT INTO skills (skill_name, description, is_active) VALUES
  ('Lập trình Python',             'Sử dụng Python để lập trình robot, AI và tự động hóa',             true),
  ('Lập trình C/C++ nhúng',        'Lập trình vi điều khiển Arduino, STM32',                           true),
  ('Lập trình Scratch/Blockly',    'Lập trình kéo thả cho học sinh cấp 2-3 mới bắt đầu',              true),
  ('Điều khiển robot LEGO',        'Sử dụng bộ kit LEGO Mindstorms/Spike để xây dựng robot',           true),
  ('Lập trình ROS',                'Robot Operating System - nền tảng phần mềm robot nâng cao',        true),
  ('Machine Learning cơ bản',      'Thuật toán học máy: phân loại, hồi quy, phân cụm',                true),
  ('Computer Vision',              'OpenCV, nhận dạng hình ảnh, phát hiện đối tượng',                  true),
  ('Thiết kế mạch điện tử',        'KiCad, thiết kế và hàn mạch PCB',                                 true),
  ('Thiết kế 3D (Fusion 360)',     'Thiết kế mô hình 3D cho robot và sản phẩm kỹ thuật',              true),
  ('Lập trình Drone',              'Mission Planner, ArduPilot, lập trình bay tự động',               true),
  ('IoT & Arduino',                'Kết nối cảm biến, WiFi, giao tiếp MQTT/HTTP',                     true),
  ('Xử lý dữ liệu & Excel',        'Phân tích dữ liệu, biểu đồ, báo cáo kết quả thực nghiệm',       true),
  ('Thuyết trình kỹ thuật',        'Trình bày dự án STEM trước học sinh và giáo viên',                true),
  ('Quản lý lớp học STEM',         'Kỹ năng tổ chức, quản lý học sinh trong môi trường thực hành',   true),
  ('Vận hành thiết bị an toàn',    'Quy trình an toàn khi vận hành robot, drone và thiết bị điện',   true);


-- =========================
-- G) USER_SKILLS
-- =========================
INSERT INTO user_skills (user_id, skill_id, is_active) VALUES
  -- Lê Hoàng Nam (teacher1) - chuyên Robot
  (4, 1, true), (4, 2, true), (4, 4, true), (4, 5, true), (4, 9, true), (4, 13, true), (4, 14, true),
  -- Phạm Thị Thu (teacher2) - chuyên AI
  (5, 1, true), (5, 6, true), (5, 7, true), (5, 12, true), (5, 13, true),
  -- Hoàng Minh Khoa (teacher3) - chuyên IoT/Drone
  (6, 2, true), (6, 8, true), (6, 10, true), (6, 11, true), (6, 15, true),
  -- Vũ Thanh Tùng (ta1)
  (7, 1, true), (7, 3, true), (7, 4, true), (7, 14, true), (7, 15, true),
  -- Đỗ Thị Hương (ta2)
  (8, 1, true), (8, 6, true), (8, 7, true), (8, 12, true),
  -- Bùi Quang Hải (ta3)
  (9, 2, true), (9, 11, true), (9, 10, true), (9, 15, true),
  -- Cao Thị Bích Ngọc (teacher4 - inactive)
  (12, 1, false), (12, 9, false);


-- =========================
-- H) TEAM_TOPICS
-- =========================
INSERT INTO team_topics (team_id, topic_id, is_active) VALUES
  (1, 1,  true), (1, 9,  true), (1, 6, true),  -- Team Robot: Lập trình Robot, Cánh tay Robot, Điện tử
  (2, 2,  true), (2, 7,  true), (2, 10, true), -- Team AI: AI, Toán, Xử lý hình ảnh
  (3, 3,  true), (3, 4,  true), (3, 6, true),  -- Team IoT: IoT, Drone, Điện tử
  (4, 5,  true), (4, 8,  true);                -- Team Ops: In 3D, Tư duy STEM


-- =========================
-- I) COURSES
-- =========================
INSERT INTO courses (course_code, course_name, description, is_active) VALUES
  ('CRS-ROBOT-BAS', 'Robotics Cơ Bản',          'Khóa học nhập môn robot dành cho học sinh THPT chưa có kiến thức nền. Bao gồm lắp ráp, lập trình và thuyết trình dự án.', true),
  ('CRS-ROBOT-ADV', 'Robotics Nâng Cao',         'Khóa học chuyên sâu về lập trình robot tự hành, cánh tay robot và tích hợp cảm biến cho học sinh đã có nền tảng.', true),
  ('CRS-AI-INT',    'AI & Machine Learning',     'Giới thiệu trí tuệ nhân tạo: thuật toán học máy, xử lý hình ảnh, chatbot ứng dụng thực tế bằng Python.', true),
  ('CRS-DRONE-FLY', 'Drone & Lập Trình Bay',     'Khóa học thiết kế, lắp ráp và lập trình drone. Học sinh sẽ thực hành bay drone thực tế ngoài trời.', true),
  ('CRS-IOT-BASIC', 'IoT Căn Bản',               'Kết nối thế giới thực với Internet: cảm biến, Arduino, ESP32, MQTT và ứng dụng nhà thông minh.', true),
  ('CRS-STEM-CAMP', 'STEM Summer Camp',           'Chương trình trải nghiệm STEM cường độ cao trong 5 ngày, kết hợp robot, drone, in 3D và AI.', true);


-- =========================
-- J) SUBJECTS
-- =========================
INSERT INTO subjects (subject_code, subject_name, is_active, description, topic_id, number_of_session) VALUES
  ('SUB-R01', 'Lắp ráp Robot LEGO Spike',      true, 'Học sinh làm quen với bộ kit LEGO Spike Prime, lắp ráp robot theo hướng dẫn và tự do sáng tạo.', 1, 4),
  ('SUB-R02', 'Lập trình Robot tránh vật cản', true, 'Sử dụng cảm biến siêu âm và hồng ngoại để lập trình robot tự tránh chướng ngại vật.', 1, 6),
  ('SUB-R03', 'Cánh tay Robot 6DOF',           true, 'Nguyên lý động học, lập trình điều khiển cánh tay robot 6 bậc tự do bằng Python và ROS.', 9, 8),
  ('SUB-A01', 'Python cho AI',                 true, 'Nền tảng Python: biến, vòng lặp, hàm, thư viện NumPy/Pandas cho học sinh cấp 3.', 2, 5),
  ('SUB-A02', 'Nhận diện hình ảnh với OpenCV', true, 'Xử lý ảnh cơ bản, phát hiện khuôn mặt và vật thể bằng OpenCV và Python.', 10, 6),
  ('SUB-A03', 'Huấn luyện mô hình AI đơn giản',true, 'Teachable Machine, scikit-learn: học sinh tự huấn luyện mô hình phân loại ảnh.', 2, 4),
  ('SUB-D01', 'Cơ bản về Drone',               true, 'Nguyên lý bay, các bộ phận drone, quy định pháp luật và an toàn khi vận hành UAV.', 4, 3),
  ('SUB-D02', 'Lập trình Drone tự động',       true, 'Sử dụng Tello SDK và Python để lập trình drone bay theo lộ trình tự động.', 4, 6),
  ('SUB-I01', 'Arduino & Cảm biến',            true, 'Lập trình Arduino UNO, đọc cảm biến nhiệt độ, ánh sáng, khoảng cách và hiển thị LCD.', 3, 5),
  ('SUB-I02', 'Dự án Nhà thông minh IoT',      true, 'Xây dựng hệ thống nhà thông minh mini: điều khiển đèn, quạt, khóa cửa qua smartphone.', 3, 6),
  ('SUB-S01', 'Tư duy Thiết kế STEM',          true, 'Design Thinking: xác định vấn đề, ý tưởng, nguyên mẫu và kiểm thử giải pháp STEM.', 8, 3),
  ('SUB-S02', 'In 3D & Thiết kế Sản phẩm',    true, 'Thiết kế mô hình 3D bằng Tinkercad/Fusion 360 và in sản phẩm thực tế bằng máy in 3D FDM.', 5, 4);


-- =========================
-- K) COURSE_SUBJECTS
-- =========================
INSERT INTO course_subjects (course_id, subject_id, is_active) VALUES
  -- Robotics Cơ Bản
  (1, 1, true), (1, 2, true), (1, 11, true),
  -- Robotics Nâng Cao
  (2, 2, true), (2, 3, true),
  -- AI & ML
  (3, 4, true), (3, 5, true), (3, 6, true),
  -- Drone
  (4, 7, true), (4, 8, true),
  -- IoT
  (5, 9, true), (5, 10, true),
  -- STEM Camp (multi-topic)
  (6, 1, true), (6, 4, true), (6, 7, true), (6, 12, true), (6, 11, true);


-- =========================
-- L) SUBJECT_SKILLS
-- =========================
INSERT INTO subject_skills (subject_id, skill_id, is_active) VALUES
  (1,  4, true), (1,  3, true),                    -- LEGO Spike
  (2,  4, true), (2,  2, true),                    -- Tránh vật cản
  (3,  5, true), (3,  1, true), (3,  9, true),     -- Cánh tay robot
  (4,  1, true), (4, 12, true),                    -- Python cho AI
  (5,  1, true), (5,  7, true),                    -- OpenCV
  (6,  1, true), (6,  6, true),                    -- Huấn luyện AI
  (7, 15, true),                                    -- Cơ bản Drone
  (8, 10, true), (8,  1, true),                    -- Lập trình Drone
  (9,  2, true), (9, 11, true),                    -- Arduino
  (10, 11, true),(10, 2, true),                    -- Nhà thông minh
  (11, 13, true),(11, 8, true),                    -- Tư duy thiết kế
  (12, 9, true), (12, 13, true);                   -- In 3D


-- =========================
-- M) EVENTS
-- =========================
INSERT INTO events (event_code, event_name, is_active, description, duration) VALUES
  ('EVT-ROBOTCON-2025', 'Cuộc thi Robot FSTEM 2025',        true, 'Cuộc thi lập trình và điều khiển robot cấp trường cho học sinh THPT toàn TP.HCM. Các đội thi 3-5 người.', '8 hours'),
  ('EVT-AIDAY-2025',    'AI Day - Ngày hội Trí tuệ nhân tạo', true, 'Sự kiện trải nghiệm AI một ngày: workshop nhận diện khuôn mặt, chatbot, phân tích dữ liệu cho học sinh.', '6 hours'),
  ('EVT-DRONESHOW',     'Drone Light Show Workshop',         true, 'Workshop lập trình đội hình drone biểu diễn ánh sáng. Học sinh được điều khiển drone thực tế ngoài trời.', '5 hours'),
  ('EVT-STEMFEST-2025', 'STEM Festival 2025',                true, 'Lễ hội STEM cuối năm: triển lãm dự án học sinh, giao lưu giáo viên, trao giải thưởng sáng tạo.', '1 day');


-- =========================
-- N) SUBJECT_SESSIONS
-- =========================
INSERT INTO subject_sessions (title, description, subject_id, duration, session_no) VALUES
  ('LEGO Spike - Buổi 1: Làm quen', 'Giới thiệu bộ kit, lắp ráp robot cơ bản theo hướng dẫn', 1, '2 hours', 1),
  ('LEGO Spike - Buổi 2: Cảm biến', 'Kết nối cảm biến màu, khoảng cách vào robot LEGO', 1, '2 hours', 2),
  ('LEGO Spike - Buổi 3: Lập trình', 'Lập trình Scratch/Python lite điều khiển robot', 1, '2 hours', 3),
  ('LEGO Spike - Buổi 4: Dự án', 'Học sinh tự xây dựng robot giải một thử thách mini', 1, '2 hours', 4),

  ('Tránh vật cản - B1: Cảm biến SR04', 'Tìm hiểu cảm biến siêu âm HC-SR04, đo khoảng cách', 2, '2 hours', 1),
  ('Tránh vật cản - B2: Lập trình logic', 'Thuật toán tránh vật cản đơn giản với điều kiện if-else', 2, '2 hours', 2),
  ('Tránh vật cản - B3: Cảm biến hồng ngoại', 'Kết hợp cảm biến IR để phát hiện vạch kẻ đường', 2, '2 hours', 3),
  ('Tránh vật cản - B4: Tích hợp', 'Robot kết hợp nhiều cảm biến, chạy trên đường có chướng ngại vật', 2, '2 hours', 4),
  ('Tránh vật cản - B5: Thi đấu', 'Mini tournament: robot tránh vật cản trong vòng 3 phút', 2, '2 hours', 5),

  ('Python AI - B1: Biến & Kiểu dữ liệu', 'Cài đặt môi trường, biến số, chuỗi, danh sách trong Python', 4, '2 hours', 1),
  ('Python AI - B2: Vòng lặp & Hàm', 'For/while loop, định nghĩa hàm và tham số', 4, '2 hours', 2),
  ('Python AI - B3: NumPy cơ bản', 'Array, ma trận và các phép tính số học với NumPy', 4, '2 hours', 3),

  ('Drone Cơ Bản - B1: Lý thuyết', 'Nguyên lý bay, cấu tạo drone, quy định bay ở Việt Nam', 7, '2 hours', 1),
  ('Drone Cơ Bản - B2: Thực hành an toàn', 'Quy trình khởi động, hạ cánh, bay thử trong sân có lưới bảo vệ', 7, '2 hours', 2),

  ('Arduino - B1: Blink LED', 'Kết nối Arduino, lập trình LED nhấp nháy, nút nhấn', 9, '2 hours', 1),
  ('Arduino - B2: Cảm biến nhiệt độ', 'Đọc dữ liệu DHT22, hiển thị trên Serial Monitor và LCD I2C', 9, '2 hours', 2),
  ('Arduino - B3: Servo & DC Motor', 'Điều khiển động cơ servo và DC motor qua PWM', 9, '2 hours', 3);


-- =========================
-- O) EVENT_SESSIONS
-- =========================
INSERT INTO event_sessions (title, description, event_id, duration, session_no) VALUES
  ('Robot Con - Khai mạc & Giới thiệu luật', 'Lễ khai mạc, giới thiệu ban giám khảo và luật thi đấu robot', 1, '1 hour', 1),
  ('Robot Con - Vòng sơ loại', 'Các đội thi vòng sơ loại, robot hoàn thành bản đồ thử thách', 1, '3 hours', 2),
  ('Robot Con - Chung kết & Trao giải', 'Top 8 đội vào chung kết, trao giải và giao lưu', 1, '2 hours', 3),

  ('AI Day - Workshop OpenCV', 'Học sinh trải nghiệm nhận dạng khuôn mặt và cảm xúc realtime', 2, '2 hours', 1),
  ('AI Day - Workshop Chatbot', 'Xây dựng chatbot đơn giản trả lời câu hỏi về STEM', 2, '2 hours', 2),

  ('Drone Show - Lý thuyết đội hình', 'Giới thiệu cách lập trình đội hình drone đồng bộ', 3, '1 hour', 1),
  ('Drone Show - Thực hành ngoài trời', 'Học sinh điều khiển drone theo đội hình đã lập trình', 3, '3 hours', 2);


-- =========================
-- P) EVENT_SESSION_TOPICS & SKILLS
-- =========================
INSERT INTO event_session_topics (event_session_id, topic_id, is_active) VALUES
  (1, 1, true), (2, 1, true), (3, 1, true),   -- Robot Con -> Lập trình Robot
  (4, 2, true), (4, 10, true),                  -- AI Day OpenCV -> AI, Xử lý hình ảnh
  (5, 2, true),                                  -- AI Day Chatbot -> AI
  (6, 4, true), (7, 4, true);                   -- Drone Show -> Drone

INSERT INTO event_session_skills (event_session_id, skill_id, is_active) VALUES
  (2, 4, true), (2, 2, true), (2, 5, true),    -- Sơ loại robot
  (4, 7, true), (4, 1, true),                   -- OpenCV
  (5, 1, true), (5, 6, true),                   -- Chatbot
  (6, 10, true), (7, 10, true), (7, 15, true);  -- Drone


-- =========================
-- Q) CATEGORIES & EQUIPMENT
-- =========================
INSERT INTO categories (category_name, description) VALUES
  ('Robot Giáo Dục',       'Các bộ kit và robot dùng trong giảng dạy STEM cấp 3'),
  ('Drone & UAV',          'Máy bay không người lái phục vụ khóa học và sự kiện'),
  ('Thiết bị Điện tử',     'Arduino, Raspberry Pi, cảm biến và linh kiện điện tử'),
  ('Cánh tay Robot',       'Cánh tay robot công nghiệp và giáo dục'),
  ('Máy In 3D',            'Máy in 3D FDM và phụ kiện'),
  ('Thiết bị Trình chiếu', 'Màn hình, máy chiếu, smart TV cho phòng học STEM');

INSERT INTO equipment (category_id, sponsored_by, equipment_name, equipment_code, handover_minute, status, description, img_link) VALUES
  -- Robot LEGO
  (1, 'FSTEM Foundation', 'LEGO Spike Prime Set #1',      'EQ-LEGO-SP-001', '15', 'available', 'Bộ kit LEGO Spike Prime đầy đủ 523 chi tiết, dùng cho lớp robotics cơ bản', 'https://cdn.fstem.edu.vn/equipment/lego-spike-001.jpg'),
  (1, 'FSTEM Foundation', 'LEGO Spike Prime Set #2',      'EQ-LEGO-SP-002', '15', 'available', 'Bộ kit LEGO Spike Prime thứ hai', 'https://cdn.fstem.edu.vn/equipment/lego-spike-002.jpg'),
  (1, 'FSTEM Foundation', 'LEGO Spike Prime Set #3',      'EQ-LEGO-SP-003', '15', 'available', 'Bộ kit LEGO Spike Prime thứ ba', 'https://cdn.fstem.edu.vn/equipment/lego-spike-003.jpg'),
  (1, 'FSTEM Foundation', 'LEGO Spike Prime Set #4',      'EQ-LEGO-SP-004', '15', 'in_use',    'Đang cho mượn khóa học Robotics Cơ Bản', 'https://cdn.fstem.edu.vn/equipment/lego-spike-004.jpg'),
  (1, 'Viettel Foundation','Robot mBot2 (Makeblock) #1',  'EQ-MBOT-001',    '20', 'available', 'Robot lập trình mBot2 dùng Python/Scratch, kèm cảm biến đầy đủ', 'https://cdn.fstem.edu.vn/equipment/mbot2-001.jpg'),
  (1, 'Viettel Foundation','Robot mBot2 (Makeblock) #2',  'EQ-MBOT-002',    '20', 'available', 'Robot lập trình mBot2 - bộ số 2', 'https://cdn.fstem.edu.vn/equipment/mbot2-002.jpg'),
  -- Drone
  (2, 'DJI Vietnam',      'DJI Tello EDU #1',             'EQ-TELLO-001',   '10', 'available', 'Drone DJI Tello dành cho giáo dục, lập trình Python SDK', 'https://cdn.fstem.edu.vn/equipment/tello-001.jpg'),
  (2, 'DJI Vietnam',      'DJI Tello EDU #2',             'EQ-TELLO-002',   '10', 'available', 'Drone DJI Tello - chiếc số 2', 'https://cdn.fstem.edu.vn/equipment/tello-002.jpg'),
  (2, 'DJI Vietnam',      'DJI Tello EDU #3',             'EQ-TELLO-003',   '10', 'in_use',    'Đang sử dụng trong khóa Drone', 'https://cdn.fstem.edu.vn/equipment/tello-003.jpg'),
  (2, 'DJI Vietnam',      'DJI Tello EDU #4',             'EQ-TELLO-004',   '10', 'maintenance','Đang bảo trì cánh quạt bị hỏng', 'https://cdn.fstem.edu.vn/equipment/tello-004.jpg'),
  (2, 'FSTEM Foundation', 'Drone đua mini (Eachine E010) #1','EQ-RACE-001', '10', 'available', 'Drone đua mini cho học sinh mới học điều khiển tay', 'https://cdn.fstem.edu.vn/equipment/race-drone-001.jpg'),
  -- Cánh tay robot
  (4, 'ABB Vietnam',      'Cánh tay Robot uArm Swift Pro #1','EQ-UARM-001', '30', 'available', 'Cánh tay robot 4DOF uArm Swift Pro, kết nối Python/Arduino', 'https://cdn.fstem.edu.vn/equipment/uarm-001.jpg'),
  (4, 'ABB Vietnam',      'Cánh tay Robot uArm Swift Pro #2','EQ-UARM-002', '30', 'available', 'Cánh tay robot uArm thứ 2', 'https://cdn.fstem.edu.vn/equipment/uarm-002.jpg'),
  (4, 'FSTEM Foundation', 'Cánh tay Robot Dobot Magician', 'EQ-DOBOT-001', '30', 'available', 'Cánh tay robot Dobot Magician 4DOF, kéo dài 320mm, chính xác 0.2mm', 'https://cdn.fstem.edu.vn/equipment/dobot-001.jpg'),
  -- Điện tử
  (3, 'FSTEM Foundation', 'Bộ kit Arduino Starter #1',    'EQ-ARD-KIT-001', '10', 'available', 'Arduino UNO R3 + bộ cảm biến 37 món + breadboard + dây nối', 'https://cdn.fstem.edu.vn/equipment/arduino-kit-001.jpg'),
  (3, 'FSTEM Foundation', 'Bộ kit Arduino Starter #2',    'EQ-ARD-KIT-002', '10', 'available', 'Bộ kit Arduino thứ 2', 'https://cdn.fstem.edu.vn/equipment/arduino-kit-002.jpg'),
  (3, 'FSTEM Foundation', 'Bộ kit Arduino Starter #3',    'EQ-ARD-KIT-003', '10', 'available', 'Bộ kit Arduino thứ 3', 'https://cdn.fstem.edu.vn/equipment/arduino-kit-003.jpg'),
  (3, 'FSTEM Foundation', 'Raspberry Pi 4 Model B (8GB) #1','EQ-RPI-001',  '15', 'available', 'Raspberry Pi 4B 8GB RAM, thẻ SD 64GB, nguồn, case tản nhiệt', 'https://cdn.fstem.edu.vn/equipment/rpi4-001.jpg'),
  (3, 'FSTEM Foundation', 'Raspberry Pi 4 Model B (8GB) #2','EQ-RPI-002',  '15', 'available', 'Raspberry Pi 4B thứ 2', 'https://cdn.fstem.edu.vn/equipment/rpi4-002.jpg'),
  -- Máy in 3D
  (5, 'Creality Vietnam', 'Máy in 3D Creality Ender 3 Pro #1','EQ-3DP-001', '30', 'available', 'Máy in 3D FDM Creality Ender 3 Pro, khổ in 220x220x250mm', 'https://cdn.fstem.edu.vn/equipment/ender3-001.jpg'),
  (5, 'Creality Vietnam', 'Máy in 3D Creality Ender 3 Pro #2','EQ-3DP-002', '30', 'maintenance','Đang hiệu chỉnh bàn in', 'https://cdn.fstem.edu.vn/equipment/ender3-002.jpg'),
  -- Thiết bị trình chiếu
  (6, 'Samsung Vietnam',  'Smart TV Samsung 65" #1',       'EQ-TV-001',     '10', 'available', 'Smart TV 65 inch 4K dùng làm màn hình trình chiếu phòng học STEM A', 'https://cdn.fstem.edu.vn/equipment/tv-001.jpg'),
  (6, 'Samsung Vietnam',  'Smart TV Samsung 65" #2',       'EQ-TV-002',     '10', 'available', 'Smart TV 65 inch 4K phòng học STEM B', 'https://cdn.fstem.edu.vn/equipment/tv-002.jpg');


-- =========================
-- R) REQUESTS
-- =========================
INSERT INTO requests (sales_user_id, subject_id, course_id, event_id, start_date, sessions_required,
                      request_code, request_name, customer_name, note, status,
                      approved_at, approved_by_user_id) VALUES
  -- Yêu cầu dạy tại trường THPT
  (3, NULL, 1, NULL, '2025-02-10', 12,
   'REQ-2025-001', 'Khóa Robotics CB - THPT Lê Quý Đôn',    'THPT Lê Quý Đôn Q3',
   'Học sinh lớp 10, chưa có kiến thức STEM. Cần 6 bộ kit LEGO.', 'APPROVED',
   '2025-02-05 09:00:00', 2),

  (11, NULL, 3, NULL, '2025-02-17', 15,
   'REQ-2025-002', 'AI & ML - THPT Nguyễn Thị Minh Khai',   'THPT Nguyễn Thị Minh Khai',
   'Học sinh lớp 11 chuyên Toán-Tin, đã biết Python cơ bản.', 'APPROVED',
   '2025-02-10 10:30:00', 2),

  (3, NULL, 4, NULL, '2025-03-01', 9,
   'REQ-2025-003', 'Drone Workshop - THPT Trần Đại Nghĩa',   'THPT Trần Đại Nghĩa',
   'Học sinh lớp 12, cần thực hành bay outdoor. Nhà trường có sân lớn.', 'APPROVED',
   '2025-02-20 14:00:00', 2),

  (11, NULL, NULL, 1, '2025-03-15', 1,
   'REQ-2025-004', 'FSTEM Robot Contest 2025',                'FSTEM Internal Event',
   'Tổ chức cuộc thi robot nội bộ cho các trường đối tác tham dự.', 'APPROVED',
   '2025-02-28 08:00:00', 1),

  (3, NULL, 5, NULL, '2025-04-01', 12,
   'REQ-2025-005', 'IoT Căn Bản - THPT Võ Thị Sáu',          'THPT Võ Thị Sáu',
   'Lớp chuyên lý, muốn học IoT và smart home project.', 'IN_PROGRESS',
   NULL, NULL),

  (11, NULL, 6, NULL, '2025-06-15', 5,
   'REQ-2025-006', 'STEM Summer Camp 2025',                   'Trường Quốc tế BIS',
   '50 học sinh, cần camp 5 ngày full-day kết hợp nhiều chủ đề STEM.', 'DRAFT',
   NULL, NULL);


-- =========================
-- S) SESSIONS
-- =========================
INSERT INTO sessions (request_id, session_no, start_at, end_at, notes, status,
                       subject_session_id, teachers_required, tas_required, location, is_online) VALUES
  -- REQ-001: Robotics CB tại THPT Lê Quý Đôn (12 buổi, lấy mẫu 4 buổi đầu)
  (1, 1, '2025-02-10 08:00:00', '2025-02-10 10:00:00', 'Buổi khai giảng, phát kit LEGO', 'completed',     1, 1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),
  (1, 2, '2025-02-13 08:00:00', '2025-02-13 10:00:00', 'Học cảm biến màu và khoảng cách', 'completed',    2, 1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),
  (1, 3, '2025-02-17 08:00:00', '2025-02-17 10:00:00', 'Lập trình Scratch điều khiển robot', 'completed', 3, 1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),
  (1, 4, '2025-02-20 08:00:00', '2025-02-20 10:00:00', 'Buổi thực hành dự án mini',        'scheduled',  4, 1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),

  -- REQ-002: AI tại THPT NTMK (3 buổi mẫu)
  (2, 1, '2025-02-17 13:30:00', '2025-02-17 15:30:00', 'Giới thiệu Python và môi trường', 'completed',   10, 1, 1, 'THPT Nguyễn Thị Minh Khai - Lab 203',  false),
  (2, 2, '2025-02-24 13:30:00', '2025-02-24 15:30:00', 'Vòng lặp và hàm Python',          'completed',   11, 1, 1, 'THPT Nguyễn Thị Minh Khai - Lab 203',  false),
  (2, 3, '2025-03-03 13:30:00', '2025-03-03 15:30:00', 'NumPy arrays và phép tính ma trận','scheduled',  12, 1, 1, 'THPT Nguyễn Thị Minh Khai - Lab 203',  false),

  -- REQ-003: Drone tại THPT Trần Đại Nghĩa
  (3, 1, '2025-03-01 08:00:00', '2025-03-01 10:00:00', 'Lý thuyết drone và an toàn bay',  'scheduled',   13, 1, 1, 'THPT Trần Đại Nghĩa - Phòng lý thuyết', false),
  (3, 2, '2025-03-04 08:00:00', '2025-03-04 10:00:00', 'Thực hành bay an toàn trong nhà', 'scheduled',   14, 1, 2, 'THPT Trần Đại Nghĩa - Sân thể dục',     false),

  -- REQ-004: Robot Contest
  (4, 1, '2025-03-15 07:00:00', '2025-03-15 18:00:00', 'Cuộc thi robot cả ngày',          'scheduled',  NULL, 2, 3, 'FSTEM HQ - Hội trường lớn',             false);


-- =========================
-- T) TEAM_SESSIONS
-- =========================
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  (1, 1, 1, 1), (1, 2, 1, 1), (1, 3, 1, 1), (1, 4, 1, 1),   -- Team Robot -> sessions Lê Quý Đôn
  (2, 5, 1, 1), (2, 6, 1, 1), (2, 7, 1, 1),                  -- Team AI -> sessions NTMK
  (1, 8, 1, 1), (1, 9, 1, 2),                                  -- Team Robot -> sessions Drone (teacher + 2 ta)
  (1, 10, 2, 3);                                               -- All teams -> Robot Contest


-- =========================
-- U) ASSIGNMENTS
-- =========================
INSERT INTO assignments (session_id, staff_member_id, staff_role, status, assigned_by_user_id, assigned_at, reason) VALUES
  -- Session 1-4: Lê Hoàng Nam (teacher) + Vũ Thanh Tùng (TA)
  (1, 3, 'teacher', 'confirmed', 2, '2025-02-06 10:00:00', 'GV chuyên robot phụ trách'),
  (1, 6, 'ta',      'confirmed', 2, '2025-02-06 10:05:00', 'TA hỗ trợ học sinh lắp ráp'),
  (2, 3, 'teacher', 'confirmed', 2, '2025-02-06 10:00:00', NULL),
  (2, 6, 'ta',      'confirmed', 2, '2025-02-06 10:05:00', NULL),
  (3, 3, 'teacher', 'confirmed', 2, '2025-02-06 10:00:00', NULL),
  (3, 6, 'ta',      'confirmed', 2, '2025-02-06 10:05:00', NULL),
  (4, 3, 'teacher', 'pending',   2, '2025-02-06 10:00:00', NULL),
  (4, 6, 'ta',      'pending',   2, '2025-02-06 10:05:00', NULL),

  -- Session 5-7: AI class -> Phạm Thị Thu (teacher) + Đỗ Thị Hương (TA)
  (5, 4, 'teacher', 'confirmed', 2, '2025-02-11 09:00:00', 'GV chuyên AI'),
  (5, 7, 'ta',      'confirmed', 2, '2025-02-11 09:05:00', 'TA hỗ trợ code Python'),
  (6, 4, 'teacher', 'confirmed', 2, '2025-02-11 09:00:00', NULL),
  (6, 7, 'ta',      'confirmed', 2, '2025-02-11 09:05:00', NULL),
  (7, 4, 'teacher', 'pending',   2, '2025-02-11 09:00:00', NULL),
  (7, 7, 'ta',      'pending',   2, '2025-02-11 09:05:00', NULL),

  -- Session 8-9: Drone -> Hoàng Minh Khoa (teacher) + Bùi Quang Hải (TA)
  (8, 5, 'teacher', 'pending', 2, '2025-02-22 14:00:00', 'GV chuyên drone'),
  (8, 8, 'ta',      'pending', 2, '2025-02-22 14:05:00', NULL);


-- =========================
-- V) ATTENDANCE
-- =========================
INSERT INTO attendance (member_id, session_id, checkin_at, checkout_at, attendance_by_member_id, note) VALUES
  -- Session 1 completed
  (3, 1, '2025-02-10 07:55:00', '2025-02-10 10:05:00', 1, 'Đúng giờ'),
  (6, 1, '2025-02-10 07:58:00', '2025-02-10 10:02:00', 1, 'Đúng giờ'),
  -- Session 2 completed
  (3, 2, '2025-02-13 08:00:00', '2025-02-13 10:00:00', 1, NULL),
  (6, 2, '2025-02-13 08:05:00', '2025-02-13 10:00:00', 1, 'Trễ 5 phút'),
  -- Session 3 completed
  (3, 3, '2025-02-17 07:58:00', '2025-02-17 10:03:00', 1, NULL),
  (6, 3, '2025-02-17 08:00:00', '2025-02-17 10:00:00', 1, NULL),
  -- Session 5 completed (AI class)
  (4, 5, '2025-02-17 13:28:00', '2025-02-17 15:32:00', 1, NULL),
  (7, 5, '2025-02-17 13:30:00', '2025-02-17 15:30:00', 1, NULL),
  -- Session 6 completed
  (4, 6, '2025-02-24 13:25:00', '2025-02-24 15:35:00', 1, NULL),
  (7, 6, '2025-02-24 13:30:00', '2025-02-24 15:30:00', 1, NULL);


-- =========================
-- W) RESERVATIONS & EQUIPMENT_RESERVATIONS
-- =========================
INSERT INTO reservations (created_by_user_id, start_at, end_at) VALUES
  (3,  '2025-02-10 07:30:00', '2025-02-10 10:30:00'),  -- res 1: LEGO cho Lê Quý Đôn buổi 1
  (3,  '2025-02-13 07:30:00', '2025-02-13 10:30:00'),  -- res 2: buổi 2
  (3,  '2025-02-17 07:30:00', '2025-02-17 10:30:00'),  -- res 3: buổi 3
  (11, '2025-02-17 13:00:00', '2025-02-17 16:00:00'),  -- res 4: Arduino cho AI class
  (3,  '2025-03-01 07:30:00', '2025-03-01 11:00:00'),  -- res 5: Drone buổi 1
  (3,  '2025-03-04 07:30:00', '2025-03-04 11:00:00');  -- res 6: Drone buổi 2

INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  -- LEGO Set 1-4 cho buổi 1
  (1, 1, false), (1, 2, false), (1, 3, false), (1, 4, false),
  -- buổi 2
  (2, 1, false), (2, 2, false), (2, 3, false), (2, 4, false),
  -- buổi 3 - set 4 cancelled (hỏng)
  (3, 1, false), (3, 2, false), (3, 3, false), (3, 4, true),
  -- Arduino kits cho AI session
  (4, 15, false), (4, 16, false),
  -- Drone buổi 1: Tello 1,2 + 1 race drone
  (5, 7, false), (5, 8, false), (5, 11, false),
  -- Drone buổi 2: Tello 1,2,3 (tello 4 maintenance)
  (6, 7, false), (6, 8, false), (6, 9, false);


-- =========================
-- X) BORROWINGS & EQUIPMENT_BORROWINGS
-- =========================
INSERT INTO borrowings (status, description, note, borrowed_by_member_id, lent_by_member_id, returned_due_date) VALUES
  ('returned',    'Mượn LEGO Spike cho khóa Robot CB', 'Trả đúng hạn, tình trạng tốt',         3, 9, '2025-02-21 17:00:00'),
  ('in_progress', 'Mượn Dobot Magician thực hành',     'GV Lê Hoàng Nam mượn cho demo lớp',    3, 9, '2025-03-07 17:00:00'),
  ('overdue',     'Mượn Raspberry Pi cho dự án IoT',   'Quá hạn 3 ngày, đã nhắc nhở qua email', 5, 9, '2025-02-14 17:00:00');

INSERT INTO equipment_borrowings (borrowing_id, equipment_id, status, checkout_at, checkin_at, received_by_member_id) VALUES
  (1, 1, 'returned',    '2025-02-10 07:00:00', '2025-02-20 17:30:00', 9),
  (1, 2, 'returned',    '2025-02-10 07:00:00', '2025-02-20 17:30:00', 9),
  (2, 14, 'in_progress','2025-02-24 09:00:00', NULL,                  NULL),
  (3, 18, 'overdue',    '2025-02-07 14:00:00', NULL,                  NULL);


-- =========================
-- Y) CONTRACTS & TASK_REPORTS & TRANSACTIONS
-- =========================
INSERT INTO contracts (created_by_user_id, session_id, amount, contract_code, is_paid) VALUES
  (2, 1, 2500000, 'CTR-2025-001-S1', true),
  (2, 2, 2500000, 'CTR-2025-001-S2', true),
  (2, 3, 2500000, 'CTR-2025-001-S3', true),
  (2, 5, 3000000, 'CTR-2025-002-S1', true),
  (2, 6, 3000000, 'CTR-2025-002-S2', true);

INSERT INTO task_reports (user_id, request_id, session_id, title, description, start_at, end_at) VALUES
  (4, 1, 1, 'Báo cáo buổi 1 - Lê Quý Đôn',     'Học sinh tham gia đầy đủ, lắp ráp được robot cơ bản', '2025-02-10 08:00:00', '2025-02-10 10:00:00'),
  (4, 1, 2, 'Báo cáo buổi 2 - Lê Quý Đôn',     'Học sinh hiểu được cảm biến, 2 nhóm gặp khó khăn',    '2025-02-13 08:00:00', '2025-02-13 10:00:00'),
  (5, 2, 5, 'Báo cáo AI buổi 1 - NTMK',         'Python căn bản đi tốt, học sinh hứng thú',             '2025-02-17 13:30:00', '2025-02-17 15:30:00');

INSERT INTO transactions (amount, user_id, type, task_report_id, description, approval_status, approved_by_user_id, approved_at) VALUES
  (2500000, 4, 'INCOME', 1, 'Thanh toán buổi 1 khóa Robotics CB - THPT Lê Quý Đôn', 'approved', 2, '2025-02-11 09:00:00'),
  (2500000, 4, 'INCOME', 2, 'Thanh toán buổi 2 khóa Robotics CB - THPT Lê Quý Đôn', 'approved', 2, '2025-02-14 09:00:00'),
  (3000000, 5, 'INCOME', 3, 'Thanh toán buổi 1 khóa AI - THPT Nguyễn Thị Minh Khai','approved', 2, '2025-02-18 10:00:00'),
  (500000,  7, 'EXPENSE',NULL,'Chi phí mua phụ kiện cảm biến Arduino bổ sung',        'approved', 2, '2025-02-15 14:00:00'),
  (200000,  7, 'EXPENSE',NULL,'Chi phí in tài liệu học sinh 30 bộ',                   'pending',  NULL, NULL);


-- =========================
-- Z) NOTIFICATIONS & AUDIT_LOGS
-- =========================
INSERT INTO notifications (user_id, type, title, message) VALUES
  (4,  'assignment',  'Bạn được phân công dạy', 'Bạn được phân công dạy buổi 4 - THPT Lê Quý Đôn vào 20/02/2025'),
  (5,  'assignment',  'Bạn được phân công dạy', 'Bạn được phân công dạy buổi 3 AI tại THPT NTMK vào 03/03/2025'),
  (6,  'assignment',  'Bạn được phân công', 'Bạn được phân công làm TA buổi 4 - THPT Lê Quý Đôn'),
  (3,  'request',     'Yêu cầu mới được duyệt', 'Yêu cầu REQ-2025-001 đã được phê duyệt, sắp xếp lịch dạy'),
  (11, 'request',     'Yêu cầu mới được duyệt', 'Yêu cầu REQ-2025-002 AI & ML đã được phê duyệt'),
  (9,  'equipment',   'Thiết bị quá hạn trả', 'Raspberry Pi EQ-RPI-002 đã quá hạn trả 3 ngày, vui lòng liên hệ mượn'),
  (2,  'system',      'Báo cáo tuần', 'Báo cáo hoạt động tuần 07/2025 đã sẵn sàng');

INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description) VALUES
  (2, 'APPROVE_REQUEST', 'requests', 1, 'Phê duyệt yêu cầu REQ-2025-001 khóa Robotics CB tại THPT Lê Quý Đôn'),
  (2, 'APPROVE_REQUEST', 'requests', 2, 'Phê duyệt yêu cầu REQ-2025-002 AI & ML tại THPT Nguyễn Thị Minh Khai'),
  (2, 'APPROVE_REQUEST', 'requests', 3, 'Phê duyệt yêu cầu REQ-2025-003 Drone tại THPT Trần Đại Nghĩa'),
  (2, 'CREATE_ASSIGNMENT','assignments', 1, 'Phân công GV Lê Hoàng Nam dạy buổi 1 REQ-001'),
  (2, 'APPROVE_TRANSACTION','transactions', 1, 'Duyệt thanh toán 2,500,000 VND buổi 1 Robotics CB'),
  (3, 'CREATE_REQUEST',  'requests', 5, 'Tạo yêu cầu mới REQ-2025-005 IoT cho THPT Võ Thị Sáu'),
  (9, 'LEND_EQUIPMENT',  'equipment_borrowings', 2, 'Cho mượn Dobot Magician EQ-DOBOT-001 cho GV Lê Hoàng Nam');