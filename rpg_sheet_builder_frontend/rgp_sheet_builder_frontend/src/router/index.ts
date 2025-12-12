import { createRouter, createWebHistory } from 'vue-router';
import HomeView from '../views/HomeView.vue';
import RegisterView from '../views/RegisterView.vue';
import LoginView from '../views/LoginView.vue';
import ProfileView from '../views/ProfileView.vue';
import { useAuthStore } from '../stores/authStore';

const routes = [
  {
    path: '/',
    name: 'Home',
    component: () => import('../views/HomeView.vue')
  },
  {
    path: '/profile',
    name: 'Profile',
    component: () => import('../views/ProfileView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/template-creator',
    name: 'TemplateCreator',
    component: () => import('../views/TemplateCreatorView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/template-editor/:id?',
    name: 'TemplateEditor',
    component: () => import('../views/TemplateEditorView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/character-sheet/:templateId/:characterId?',
    name: 'CharacterSheet',
    component: () => import('../views/CharacterSheetView.vue'),
    meta: { requiresAuth: true }
  },
  {
    path: '/character-creator',
    name: 'CharacterCreator',
    component: () => import('../views/CharacterCreatorView.vue'),
    meta: { requiresAuth: true }
  }
];

const router = createRouter({
  history: createWebHistory(),
  routes
});

router.beforeEach((to, from, next) => {
  const authStore = useAuthStore();
  
  if (to.meta.requiresAuth && !authStore.token) {
    next('/');
  } else {
    next();
  }
});

export default router;
