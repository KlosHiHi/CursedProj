-- MySQL dump 10.13  Distrib 8.0.46, for Win64 (x86_64)
--
-- Host: localhost    Database: oxide_db
-- ------------------------------------------------------
-- Server version	8.0.46

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `category`
--

DROP TABLE IF EXISTS `category`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `category` (
  `category_id` char(36) NOT NULL,
  `name` varchar(50) NOT NULL,
  `icon_name` varchar(30) NOT NULL DEFAULT 'default',
  PRIMARY KEY (`category_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `category`
--

LOCK TABLES `category` WRITE;
/*!40000 ALTER TABLE `category` DISABLE KEYS */;
INSERT INTO `category` VALUES ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa','Работа','water'),('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb','Личное','star'),('cccccccc-cccc-cccc-cccc-cccccccccccc','Идеи','leaf'),('dddddddd-dddd-dddd-dddd-dddddddddddd','Путешествия','planet');
/*!40000 ALTER TABLE `category` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `comment`
--

DROP TABLE IF EXISTS `comment`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `comment` (
  `comment_id` char(36) NOT NULL,
  `user_id` char(36) NOT NULL,
  `note_id` char(36) NOT NULL,
  `content` varchar(300) NOT NULL,
  PRIMARY KEY (`comment_id`),
  KEY `fk_comment_users_idx` (`user_id`),
  KEY `fk_comment_notes_idx` (`note_id`),
  CONSTRAINT `fk_comment_notes` FOREIGN KEY (`note_id`) REFERENCES `note` (`note_id`) ON UPDATE CASCADE,
  CONSTRAINT `fk_comment_users` FOREIGN KEY (`user_id`) REFERENCES `user` (`user_id`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `comment`
--

LOCK TABLES `comment` WRITE;
/*!40000 ALTER TABLE `comment` DISABLE KEYS */;
INSERT INTO `comment` VALUES ('c0000000-0000-0000-0000-000000000001','d8dd2c37-4249-4553-bc7e-d6742f68c68b','eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee','Как администратор, подтверждаю план.'),('c0000000-0000-0000-0000-000000000002','c14cd850-9911-4815-9e74-271e625f2b7c','eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee','Спасибо, зафиксировал.'),('c0000000-0000-0000-0000-000000000003','dcdadad6-5c27-48d3-9881-a479584eb8dc','99999999-9999-9999-9999-999999999999','Идея супер, я за.'),('c0000000-0000-0000-0000-000000000004','dcdadad6-5c27-48d3-9881-a479584eb8dc','a3333333-3333-3333-3333-333333333333','Код чистый, одобряю!');
/*!40000 ALTER TABLE `comment` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `draft`
--

DROP TABLE IF EXISTS `draft`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `draft` (
  `draft_id` char(36) NOT NULL,
  `title` varchar(50) NOT NULL,
  `category_id` char(36) DEFAULT NULL,
  `last_change_time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `creation_time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `is_arhived` tinyint(1) NOT NULL DEFAULT '0',
  `is_deleted` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`draft_id`),
  KEY `fk_draft_categories_idx` (`category_id`),
  CONSTRAINT `fk_draft_categories` FOREIGN KEY (`category_id`) REFERENCES `category` (`category_id`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `draft`
--

LOCK TABLES `draft` WRITE;
/*!40000 ALTER TABLE `draft` DISABLE KEYS */;
INSERT INTO `draft` VALUES ('d1111111-1111-1111-1111-111111111111','План на неделю','aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa','2023-10-26 10:00:00','2023-10-25 10:00:00',0,0),('d2222222-2222-2222-2222-222222222222','Список покупок','bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb','2023-10-27 12:00:00','2023-10-26 12:00:00',1,0),('d3333333-3333-3333-3333-333333333333','Старая идея','cccccccc-cccc-cccc-cccc-cccccccccccc','2023-09-01 10:00:00','2023-08-30 10:00:00',0,1),('d4444444-4444-4444-4444-444444444444','Новый проект',NULL,'2023-10-28 15:00:00','2023-10-28 15:00:00',0,0);
/*!40000 ALTER TABLE `draft` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `note`
--

DROP TABLE IF EXISTS `note`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `note` (
  `note_id` char(36) NOT NULL,
  `title` varchar(50) NOT NULL,
  `content` json NOT NULL,
  `category_id` char(36) DEFAULT NULL,
  `is_commented` tinyint(1) NOT NULL DEFAULT '0',
  `creation_time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `last_change_time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `is_arhived` tinyint(1) NOT NULL DEFAULT '0',
  `is_deleted` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`note_id`),
  KEY `fk_note_category_idx` (`category_id`),
  CONSTRAINT `fk_note_category` FOREIGN KEY (`category_id`) REFERENCES `category` (`category_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `note`
--

LOCK TABLES `note` WRITE;
/*!40000 ALTER TABLE `note` DISABLE KEYS */;
INSERT INTO `note` VALUES ('2808d280-9de7-45da-a68b-087a3ef1364a',' Список задач на неделю','{\"type\": \"doc\", \"content\": [{\"type\": \"bulletList\", \"content\": [{\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Закончить отчет по проекту \\\"Альфа\\\".\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#1e88e5\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Провести встречу с командой дизайнеров (среда, 14:00).\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#1e88e5\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Ответить на письма клиентов.\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#1e88e5\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Обновить резюме.\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#1e88e5\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Настроить рабочее окружение.\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#1e88e5\"}}]}]}]}]}, {\"type\": \"paragraph\"}]}',NULL,0,'2026-12-13 19:13:34','2026-12-14 18:42:53',0,0),('28dabbc8-6843-4bfb-b021-1997073f05e9',' Вопросы для созвона с заказчиком','{\"type\": \"doc\", \"content\": [{\"type\": \"orderedList\", \"attrs\": {\"type\": null, \"start\": 1}, \"content\": [{\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Уточнить дедлайн по второму этапу. \", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Согласовать бюджет на рекламу.\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Какие есть ограничения по хостингу?\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}]}]}, {\"type\": \"listItem\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Кто принимает \", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}, {\"text\": \"финальную\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#b08d57\"}}]}, {\"text\": \" версию дизайна?\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}]}]}]}, {\"type\": \"image\", \"attrs\": {\"alt\": \"\", \"src\": \"file:///C:/Users/vaces/AppData/Local/Andesite/Images/059d95c8f1bc423cb66a91a4232a3e6e.webp\", \"title\": null, \"width\": 320, \"height\": null}}, {\"type\": \"paragraph\"}, {\"type\": \"paragraph\"}, {\"type\": \"image\", \"attrs\": {\"alt\": \"\", \"src\": \"file:///C:/Users/vaces/AppData/Local/Andesite/Images/62bd06ce2cc2400687335c3c6afd84b4.webp\", \"title\": null, \"width\": 249, \"height\": null}}, {\"type\": \"paragraph\"}]}',NULL,0,'2026-12-13 19:09:31','2026-12-14 23:49:43',0,0),('42b49674-26f2-4e23-92eb-bdceab52a905','Новая заметка, длинная','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Переночевав в гостинице в Гуаякиле, мы сели к агенту в машину и поехали на судно в Пуэрто Боливар. Доехали вопреки ожиданиям быстро, примерно за 3-4 часа. Погода была пасмурная и даже не смотря на то, что мы находимся недалеко от экватора, было прохладно. Почти все время, пока мы ехали, по обе стороны дороги были банановые плантации, но все равно в голове не укладывается: эти бананы грузят на суда в нескольких портах Эквадора десятками тысяч тонн каждый день, круглый го\", \"type\": \"text\"}]}, {\"type\": \"paragraph\", \"content\": [{\"text\": \"бананы должны расти быстрее чем грибы.\", \"type\": \"text\"}, {\"type\": \"hardBreak\"}]}, {\"type\": \"image\", \"attrs\": {\"alt\": \"\", \"src\": \"file:///C:/Users/vaces/AppData/Local/Andesite/Images/7c3603658d9e4a8aaf18dc6f23846154.webp\", \"title\": null, \"width\": 234, \"height\": null}}, {\"type\": \"paragraph\"}, {\"type\": \"heading\", \"attrs\": {\"level\": 1}, \"content\": [{\"text\": \"Дороги.\", \"type\": \"text\", \"marks\": [{\"type\": \"italic\"}]}]}, {\"type\": \"paragraph\", \"content\": [{\"text\": \"Дороги в Эквадоре практически идеальные, хотя населенные пункты выглядят очень бедно. На дорогах много интересных машин, например очень много грузовиков - древних Фордов, которые я никогда раньше не видел. А еще несколько раз на глаза попадались старенькие Жигули :) А еще если кого-то обгоняешь и есть встречная машина, она обязательно включает фары. На больших машинах - грузовиках и автобусах, обязательно красуется местный тюнинг: машины разукрашенные, либо в наклейках, и обязательно везде огромное множество светодиодов, как будто новогодние елки едут и переливаются всеми цветами.\", \"type\": \"text\"}]}, {\"type\": \"heading\", \"attrs\": {\"level\": 1}, \"content\": [{\"text\": \"Судно\", \"type\": \"text\", \"marks\": [{\"type\": \"bold\"}]}, {\"text\": \".\", \"type\": \"text\"}]}, {\"type\": \"paragraph\", \"content\": [{\"text\": \"На первый взгляд судно неплохое, в относительно хорошем состоянии, хотя и 92 года постройки. Экипаж 19 человек - 11 русских и 8 филиппинцев, включая повара. Говорят, периодически становится тоскливо от егошних кулинарных изысков. Филиппинцы здесь рядовой состав, за ними постоянно нужно следить чтобы не натворили чего, среди них только один матрос по-настоящему ответственный и с руками из нужного места, все понимает с полуслова. Остальные - типичные Равшаны да Джамшуты. , в добавок к этому он опасный человек, в том плане, что легко впадает в состояние ступора и отключает мозг: был случай как он закрыл одного матроса в трюме, тот орал и тарабанил внутри, это заметил боцман, начал орать на этого персонажа, который, в свою очередь испуганно выпучив глаза, трясущимися руками продолжал закручивать барашки. В итоге боцман его отодвинул и выпустил матроса из трюма. Общение на английском языке, но из-за акцента не всегда с первого раз понятно что филиппинцы говорят, особенно по рации. Напимер, говорит он тебе: Бикарпуль! Бикарпуль! А потом, когда уже поздно, выясняется что это было \\\"Be careful!\\\"\", \"type\": \"text\"}]}, {\"type\": \"paragraph\"}]}',NULL,0,'2026-12-13 19:06:07','2026-12-15 01:04:04',0,0),('99999999-9999-9999-9999-999999999999','Идея для приложения','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\"}]}','cccccccc-cccc-cccc-cccc-cccccccccccc',0,'2023-10-25 14:00:00','2026-12-14 19:55:08',1,0),('a1111111-1111-1111-1111-111111111111','У нас тут урок новый','{\"type\": \"doc\", \"content\": [{\"type\": \"heading\", \"attrs\": {\"level\": 1}, \"content\": [{\"text\": \"ТЕМА 1\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#e53935\"}}]}]}, {\"type\": \"paragraph\"}]}',NULL,0,'2023-11-01 10:00:00','2026-12-15 00:32:22',0,0),('a2222222-2222-2222-2222-222222222222','Заметка для удаления','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Эту заметку нужно скрыть из списка.\", \"type\": \"text\"}]}]}',NULL,1,'2023-11-02 12:00:00','2023-11-02 12:00:00',0,1),('a3333333-3333-3333-3333-333333333333','Мысли о жизни','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Ye;yj xnjnj gjvyt\", \"type\": \"text\"}]}]}',NULL,1,'2023-11-03 14:00:00','2026-12-14 23:45:40',0,0),('b1111111-1111-1111-1111-111111111111','Архитектура БД','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Таблица UserNotes должна иметь составной первичный ключ.\", \"type\": \"text\"}]}]}',NULL,0,'2023-11-04 09:30:00','2026-12-14 20:37:26',0,0),('b2222222-2222-2222-2222-222222222222','Черновик плана','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Тут пока пусто, но скоро будет план.\", \"type\": \"text\"}]}]}',NULL,0,'2023-11-05 15:00:00','2023-11-05 15:00:00',0,0),('b3333333-3333-3333-3333-333333333333','Старая заметка test1','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Удалена, но осталась в БД.\", \"type\": \"text\"}]}]}','bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',0,'2023-09-01 08:00:00','2023-09-01 08:00:00',0,1),('c81d0864-6d49-4e80-9dcd-2f44e43723ab','Длинная заметка','{\"type\": \"doc\", \"content\": [{\"type\": \"paragraph\", \"content\": [{\"text\": \"Это тестовая замфывфы ullamco laboris nisi ut aliquip ex ea \", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}, {\"text\": \"commodo\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"#e53935\"}}]}, {\"text\": \" consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur. Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mфывфывфывфывфывыввввввввфывввввввdasdollit anim id est laborum. Повторение текста для проверки переноса строк и отображения скролла внутри карточки заметки.\", \"type\": \"text\", \"marks\": [{\"type\": \"textStyle\", \"attrs\": {\"color\": \"rgb(249, 250, 251)\"}}]}]}]}',NULL,0,'2026-12-13 19:12:23','2026-12-14 23:43:09',0,0),('cacf8cad-c523-455f-b581-760dee4fb4e8','Что посетить','{\"type\": \"doc\", \"content\": [{\"type\": \"heading\", \"attrs\": {\"level\": 1}, \"content\": [{\"text\": \"Верити\", \"type\": \"text\"}]}, {\"type\": \"heading\", \"attrs\": {\"level\": 1}}, {\"type\": \"paragraph\"}]}',NULL,1,'2026-12-13 19:10:34','2026-12-14 20:53:40',0,0),('eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee','Совещание','{\"type\": \"doc\", \"content\": [{\"type\": \"heading\", \"attrs\": {\"level\": 1}, \"content\": [{\"text\": \"Повестка дня\", \"type\": \"text\"}]}, {\"type\": \"paragraph\", \"content\": [{\"text\": \"Обсудили планы на \", \"type\": \"text\"}, {\"text\": \"Q4\", \"type\": \"text\", \"marks\": [{\"type\": \"bold\"}]}, {\"text\": \".\", \"type\": \"text\"}]}]}','aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',1,'2023-10-20 09:00:00','2023-10-20 10:00:00',0,0),('ffffffff-ffff-ffff-ffff-ffffffffffff','Купить молоко','{\"type\": \"doc\", \"content\": [{\"type\": \"heading\", \"attrs\": {\"level\": 3}, \"content\": [{\"text\": \"Купить молоко 3.1\", \"type\": \"text\", \"marks\": [{\"type\": \"bold\"}, {\"type\": \"underline\"}]}]}, {\"type\": \"paragraph\"}]}','bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',0,'2023-10-22 18:00:00','2026-12-14 20:53:38',0,0);
/*!40000 ALTER TABLE `note` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `user`
--

DROP TABLE IF EXISTS `user`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `user` (
  `user_id` char(36) NOT NULL,
  `login` varchar(45) NOT NULL,
  `password` char(60) NOT NULL,
  `create_time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `last_active_time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `email` varchar(30) DEFAULT NULL,
  `is_verify` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `uq_login` (`login`),
  UNIQUE KEY `uq_email` (`email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `user`
--

LOCK TABLES `user` WRITE;
/*!40000 ALTER TABLE `user` DISABLE KEYS */;
INSERT INTO `user` VALUES ('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','111aA#','$2a$11$QtlGchlUAo38TiH0yJGMbugW4XwM3R75ozO4ea8OV1119bup/Qdxu','2026-11-19 18:56:30','2026-12-14 23:54:14','test@test.t',1),('c14cd850-9911-4815-9e74-271e625f2b7c','kloshi','$2a$11$gfwCuYJdwXcG7v8vpJU2pem9D4SRcs2P3Op3eBEqDUt7c19clLvDW','2026-11-17 19:41:30','2026-11-19 16:09:51','vaceslavvlasov420@gmail.com',0),('d8dd2c37-4249-4553-bc7e-d6742f68c68b','test','$2a$11$qhc0i5CwN9j.pU0KZHGtHOHFgxdbc0nN3dtp2xfMIsWS9HlCy8IX.','2026-11-18 19:58:52','2026-12-12 15:25:10',NULL,0),('dcdadad6-5c27-48d3-9881-a479584eb8dc','test1','$2a$11$ZWCxm5lw/cBZ2.xhTjd4wOQQJfEu42TjrGNBTzZFyZAuksstD00ha','2026-11-18 20:19:10','2026-11-18 17:19:16','',0);
/*!40000 ALTER TABLE `user` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `user_categories`
--

DROP TABLE IF EXISTS `user_categories`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `user_categories` (
  `user_id` char(36) NOT NULL,
  `category_id` char(36) NOT NULL,
  PRIMARY KEY (`user_id`,`category_id`),
  KEY `fk_user_categories_categories_idx` (`category_id`),
  CONSTRAINT `fk_user_categories_categories` FOREIGN KEY (`category_id`) REFERENCES `category` (`category_id`) ON UPDATE CASCADE,
  CONSTRAINT `fk_user_categories_users` FOREIGN KEY (`user_id`) REFERENCES `user` (`user_id`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `user_categories`
--

LOCK TABLES `user_categories` WRITE;
/*!40000 ALTER TABLE `user_categories` DISABLE KEYS */;
INSERT INTO `user_categories` VALUES ('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),('d8dd2c37-4249-4553-bc7e-d6742f68c68b','cccccccc-cccc-cccc-cccc-cccccccccccc'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','dddddddd-dddd-dddd-dddd-dddddddddddd');
/*!40000 ALTER TABLE `user_categories` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `user_drafts`
--

DROP TABLE IF EXISTS `user_drafts`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `user_drafts` (
  `user_id` char(36) NOT NULL,
  `draft_id` char(36) NOT NULL,
  PRIMARY KEY (`user_id`,`draft_id`),
  KEY `fk_user_drafts_drafts_idx` (`draft_id`),
  CONSTRAINT `fk_user_drafts_drafts` FOREIGN KEY (`draft_id`) REFERENCES `draft` (`draft_id`) ON UPDATE CASCADE,
  CONSTRAINT `fk_user_drafts_users` FOREIGN KEY (`user_id`) REFERENCES `user` (`user_id`) ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `user_drafts`
--

LOCK TABLES `user_drafts` WRITE;
/*!40000 ALTER TABLE `user_drafts` DISABLE KEYS */;
INSERT INTO `user_drafts` VALUES ('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','d1111111-1111-1111-1111-111111111111'),('c14cd850-9911-4815-9e74-271e625f2b7c','d2222222-2222-2222-2222-222222222222'),('d8dd2c37-4249-4553-bc7e-d6742f68c68b','d3333333-3333-3333-3333-333333333333'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','d4444444-4444-4444-4444-444444444444');
/*!40000 ALTER TABLE `user_drafts` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `user_notes`
--

DROP TABLE IF EXISTS `user_notes`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `user_notes` (
  `user_id` char(36) NOT NULL,
  `note_id` char(36) NOT NULL,
  `role` varchar(20) NOT NULL DEFAULT 'Владелец',
  PRIMARY KEY (`user_id`,`note_id`),
  KEY `fk_user_notes_notes_idx` (`note_id`) /*!80000 INVISIBLE */,
  CONSTRAINT `fk_user_notes_noteid` FOREIGN KEY (`note_id`) REFERENCES `note` (`note_id`) ON UPDATE CASCADE,
  CONSTRAINT `fk_user_notes_userid` FOREIGN KEY (`user_id`) REFERENCES `user` (`user_id`) ON UPDATE CASCADE,
  CONSTRAINT `chk_role_in_values` CHECK ((`role` in (_utf8mb4'Владелец',_utf8mb4'Администратор',_utf8mb4'Зритель')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `user_notes`
--

LOCK TABLES `user_notes` WRITE;
/*!40000 ALTER TABLE `user_notes` DISABLE KEYS */;
INSERT INTO `user_notes` VALUES ('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','2808d280-9de7-45da-a68b-087a3ef1364a','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','28dabbc8-6843-4bfb-b021-1997073f05e9','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','42b49674-26f2-4e23-92eb-bdceab52a905','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','a1111111-1111-1111-1111-111111111111','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','a2222222-2222-2222-2222-222222222222','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','a3333333-3333-3333-3333-333333333333','Администратор'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','b1111111-1111-1111-1111-111111111111','Зритель'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','c81d0864-6d49-4e80-9dcd-2f44e43723ab','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','cacf8cad-c523-455f-b581-760dee4fb4e8','Владелец'),('1d416022-c3d1-4e0e-a0b5-b9aca1a59efb','ffffffff-ffff-ffff-ffff-ffffffffffff','Владелец'),('c14cd850-9911-4815-9e74-271e625f2b7c','eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee','Владелец'),('d8dd2c37-4249-4553-bc7e-d6742f68c68b','99999999-9999-9999-9999-999999999999','Зритель'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','99999999-9999-9999-9999-999999999999','Владелец'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','a3333333-3333-3333-3333-333333333333','Зритель'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','b1111111-1111-1111-1111-111111111111','Владелец'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','b2222222-2222-2222-2222-222222222222','Владелец'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','b3333333-3333-3333-3333-333333333333','Владелец'),('dcdadad6-5c27-48d3-9881-a479584eb8dc','ffffffff-ffff-ffff-ffff-ffffffffffff','Зритель');
/*!40000 ALTER TABLE `user_notes` ENABLE KEYS */;
UNLOCK TABLES;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-15  4:06:19
