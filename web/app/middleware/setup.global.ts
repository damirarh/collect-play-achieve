export default defineNuxtRouteMiddleware((to) => {
  const { destination } = useInitStatus();
  const target = destination(to.path);

  if (target && to.path !== target) {
    return navigateTo(target, { replace: true });
  }
});
