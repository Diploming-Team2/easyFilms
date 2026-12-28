import odyssey from '@/assets/movies/odyssey.jpg'
import spiderMan from '@/assets/movies/spider-man.jpg'
import shawshank from '@/assets/movies/shawshank.jpg'
import avengers from '@/assets/movies/avengers.jpg'
import darkKnight from '@/assets/movies/dark-knight.jpg'
import inception from '@/assets/movies/inception.jpg'
import godfather from '@/assets/movies/godfather.jpg'
import cityOfGod from '@/assets/movies/city-of-god.jpg'
import shawshankPoster from '@/assets/movies/shawshank-poster.jpg'
import godfatherPoster from '@/assets/movies/godfather-poster.jpg'
import darkKnightPoster from '@/assets/movies/dark-knight-poster.jpg'
import godfather2Poster from '@/assets/movies/godfather-2-poster.jpg'
import inceptionPoster from '@/assets/movies/inception-poster.jpg'
import cityOfGodPoster from '@/assets/movies/city-of-god-poster.jpg'
import odysseyPoster from '@/assets/movies/odyssey-poster.jpg'
import spiderManPoster from '@/assets/movies/spider-man-poster.jpg'
import residentEvilPoster from '@/assets/movies/resident-evil-poster.jpg'
import toyStoryPoster from '@/assets/movies/toy-story-poster.jpg'
import mortalKombatPoster from '@/assets/movies/mortal-kombat-poster.jpg'
import avengersPoster from '@/assets/movies/avengers-poster.jpg'

export const heroSlides = [
  {
    badge: 'Хіт тижня',
    title: 'Одіссея',
    meta: '2026 · Пригоди · Епос · Крістофер Нолан',
    description: 'Нова кіноекранізація давньогрецького епосу Гомера про довгий і небезпечний шлях героя додому.',
    image: odyssey,
  },
  {
    badge: 'Новинка',
    title: 'Людина-павук: Новий день',
    meta: '2026 · Бойовик',
    description: 'Пітер Паркер повертається в нову пригоду, де знову поєднує подвиги й звичайне життя.',
    image: spiderMan,
  },
  {
    badge: 'Класика',
    title: 'Втеча з Шоушенка',
    meta: '1994 · Драма · IMDb 9.3',
    description: 'Історія надії та дружби за ґратами старої в’язниці.',
    image: shawshank,
  },
  {
    badge: 'Скоро',
    title: 'Месники: Судний день',
    meta: 'Грудень 2026 · Бойовик',
    description: 'Нова спільна місія найсильніших героїв, від якої залежить усе.',
    image: avengers,
  },
]

export const continueWatching = [
  { title: 'Темний лицар', timeLeft: 'Залишилось 48 хв', score: 9.0, progress: 62, image: darkKnight },
  { title: 'Початок', timeLeft: 'Залишилось 1 год 05 хв', score: 8.8, progress: 30, image: inception },
  { title: 'Хрещений батько', timeLeft: 'Залишилось 12 хв', score: 9.2, progress: 85, image: godfather },
  { title: 'Місто Бога', timeLeft: 'Залишилось 1 год 20 хв', score: 8.6, progress: 15, image: cityOfGod },
]

export const popularMovies = [
  {
    title: 'Втеча з Шоушенка',
    meta: '1994 · Драма',
    description: 'Історія надії та дружби за ґратами старої в’язниці.',
    score: 9.3,
    poster: shawshankPoster,
  },
  {
    title: 'Хрещений батько',
    meta: '1972 · Кримінал · Драма',
    description: 'Сімейна сага про владу, вірність і ціну впливу.',
    score: 9.2,
    poster: godfatherPoster,
  },
  {
    title: 'Темний лицар',
    meta: '2008 · Бойовик · Кримінал',
    description: 'Бетмен проти Джокера, який штовхає Готем до хаосу.',
    score: 9.0,
    poster: darkKnightPoster,
  },
  {
    title: 'Хрещений батько 2',
    meta: '1974 · Кримінал · Драма',
    description: 'Дві лінії: піднесення Майкла та юність Віто Корлеоне.',
    score: 9.0,
    poster: godfather2Poster,
  },
  {
    title: 'Початок',
    meta: '2010 · Фантастика · Трилер',
    description: 'Команда фахівців проникає у сни, щоб підкинути ідею.',
    score: 8.8,
    poster: inceptionPoster,
  },
  {
    title: 'Місто Бога',
    meta: '2002 · Кримінал · Драма',
    description: 'Дорослішання двох хлопців у небезпечних кварталах Ріо.',
    score: 8.6,
    poster: cityOfGodPoster,
  },
]

export const newMovies = [
  {
    title: 'Одіссея',
    meta: '2026 · Пригоди',
    description: 'Екранізація епосу Гомера від Крістофера Нолана.',
    label: 'Новинка',
    poster: odysseyPoster,
  },
  {
    title: 'Людина-павук: Новий день',
    meta: '2026 · Бойовик',
    description: 'Пітер Паркер повертається в новій пригоді.',
    label: 'Новинка',
    poster: spiderManPoster,
  },
  {
    title: 'Resident Evil: Оселя зла',
    meta: '2026 · Жахи',
    description: 'Нова кіноверсія відомої хорор-франшизи.',
    label: 'Новинка',
    poster: residentEvilPoster,
  },
  {
    title: 'Історія іграшок 5',
    meta: '2026 · Мультфільм',
    description: 'Нова історія про Вуді, Базза та їхніх друзів.',
    label: 'Новинка',
    poster: toyStoryPoster,
  },
  {
    title: 'Мортал Комбат II',
    meta: '2026 · Екшен',
    description: 'Продовження турніру за долю світів.',
    label: 'Новинка',
    poster: mortalKombatPoster,
  },
  {
    title: 'Месники: Судний день',
    meta: 'Грудень 2026 · Бойовик',
    description: 'Нова спільна місія найсильніших героїв.',
    label: 'Скоро',
    poster: avengersPoster,
  },
]
